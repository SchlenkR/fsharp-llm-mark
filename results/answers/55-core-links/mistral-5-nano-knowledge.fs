module Solution

open System
open System.Collections.Generic
open System.Threading
open System.Threading.Tasks

let private awaitWithCancellation (task: Task<'T>) (cancellationToken: CancellationToken) : Async<'T> =
    async {
        use waitCts = CancellationTokenSource.CreateLinkedTokenSource([| cancellationToken |])
        let delay = Task.Delay(Timeout.Infinite, waitCts.Token)
        let! completed =
            Async.AwaitTask(Task.WhenAny([| (task :> Task); (delay :> Task) |]))
        if cancellationToken.IsCancellationRequested then
            cancellationToken.ThrowIfCancellationRequested()
        if obj.ReferenceEquals(completed, delay) then
            return raise (OperationCanceledException())
        else
            try
                waitCts.Cancel()
            with _ ->
                ()
            return! Async.AwaitTask(task)
    }

let traverseParallel (limit: int) (check: 'a -> Async<Result<'b, 'e>>) (items: 'a list) : Async<Result<'b list, 'e>> =
    if limit < 1 then
        invalidArg "limit" "The limit must be at least 1."
    async {
        let! outerToken = Async.CancellationToken
        let itemsArray = List.toArray items
        let results = Array.zeroCreate<'b> itemsArray.Length
        let active = Dictionary<Task, int * Task<Result<'b, 'e>>>()
        let cts = CancellationTokenSource.CreateLinkedTokenSource([| outerToken |])
        let token = cts.Token
        let failureGate = obj ()
        let mutable nextIndex = 0
        let mutable failure: Choice<'e, exn> option = None

        let cancelChecks () =
            try
                cts.Cancel()
            with _ ->
                ()

        let recordFailure (value: Choice<'e, exn>) =
            let mutable shouldCancel = false
            lock failureGate (fun () ->
                if failure.IsNone then
                    failure <- Some value
                    shouldCancel <- true)
            if shouldCancel then
                cancelChecks ()

        let getFailure () =
            lock failureGate (fun () -> failure)

        let failureAsync () : Async<Result<'b list, 'e>> option =
            if outerToken.IsCancellationRequested then
                None
            else
                match getFailure () with
                | None -> None
                | Some choice ->
                    cancelChecks ()
                    if outerToken.IsCancellationRequested then
                        None
                    else
                        match choice with
                        | Choice1Of2 error ->
                            Some (async { return Error error })
                        | Choice2Of2 ex ->
                            Some (async { return raise ex })

        let runCheck item =
            async {
                try
                    let! result = check item
                    match result with
                    | Ok value -> return Ok value
                    | Error error ->
                        recordFailure (Choice1Of2 error)
                        return Error error
                with
                | :? OperationCanceledException as ex when token.IsCancellationRequested ->
                    return raise ex
                | ex ->
                    recordFailure (Choice2Of2 ex)
                    return raise ex
            }

        let startAvailable () =
            async {
                let mutable keeping = true
                while keeping do
                    let reservation =
                        lock failureGate (fun () ->
                            if failure.IsNone &&
                               not token.IsCancellationRequested &&
                               nextIndex < itemsArray.Length &&
                               active.Count < limit then
                                let index = nextIndex
                                nextIndex <- nextIndex + 1
                                Some index
                            else
                                None)
                    match reservation with
                    | None ->
                        keeping <- false
                    | Some index ->
                        let shouldStart =
                            lock failureGate (fun () ->
                                failure.IsNone && not token.IsCancellationRequested)
                        if not shouldStart then
                            keeping <- false
                        else
                            let! task =
                                Async.StartAsTask(
                                    runCheck (itemsArray.[index]),
                                    cancellationToken = token)
                            active.Add((task :> Task), (index, task))
            }

        let scheduleCleanup () =
            let tasks = active.Keys |> Seq.toArray
            if tasks.Length = 0 then
                cts.Dispose()
            else
                let all = Task.WhenAll(tasks)
                all.ContinueWith(
                    Action<Task>(fun completed ->
                        if completed.IsFaulted then
                            completed.Exception |> ignore
                        cts.Dispose()),
                    CancellationToken.None,
                    TaskContinuationOptions.ExecuteSynchronously,
                    TaskScheduler.Default) |> ignore

        let mutable finalComputation: Async<Result<'b list, 'e>> option = None

        try
            try
                do! startAvailable ()

                while active.Count > 0 && finalComputation.IsNone do
                    match failureAsync () with
                    | Some computation ->
                        finalComputation <- Some computation
                    | None ->
                        let tasks = active.Keys |> Seq.toArray
                        let! completed =
                            awaitWithCancellation (Task.WhenAny(tasks)) token
                        let index, task = active.[completed]
                        active.Remove(completed) |> ignore
                        let! result = Async.AwaitTask(task)
                        match result with
                        | Ok value ->
                            results.[index] <- value
                            do! startAvailable ()
                        | Error error ->
                            recordFailure (Choice1Of2 error)

                match finalComputation with
                | Some computation ->
                    return! computation
                | None ->
                    match failureAsync () with
                    | Some computation ->
                        return! computation
                    | None ->
                        outerToken.ThrowIfCancellationRequested()
                        return Ok (List.ofArray results)
            with
            | ex ->
                cancelChecks ()
                if outerToken.IsCancellationRequested then
                    outerToken.ThrowIfCancellationRequested()
                match failureAsync () with
                | Some computation ->
                    return! computation
                | None ->
                    return raise ex
        finally
            try
                scheduleCleanup ()
            with _ ->
                ()
    }
