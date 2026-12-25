module Solution

open System
open System.Collections.Concurrent
open System.Threading
open System.Threading.Tasks

let traverseParallel (limit: int) (check: 'a -> Async<Result<'b, 'e>>) (items: 'a list) : Async<Result<'b list, 'e>> =
    async {
        let! parentToken = Async.CancellationToken
        use cts = CancellationTokenSource.CreateLinkedTokenSource(parentToken)
        let token = cts.Token
        let effectiveLimit = max 1 limit

        let itemsArray = List.toArray items
        let n = itemsArray.Length
        let results : 'b option array = Array.create n None
        let queue = ConcurrentQueue<int * Task<Result<'b, 'e>>>()
        let gate = obj()
        let stateGate = obj()
        let mutable waiter : TaskCompletionSource<unit> option = None
        let mutable running = 0
        let mutable nextIndex = 0
        let mutable firstError : 'e option = None
        let mutable firstException : exn option = None
        let mutable externalCancelled = false

        let cancel () =
            try cts.Cancel() with _ -> ()

        let tryRecordError e =
            let shouldCancel =
                lock stateGate (fun () ->
                    if firstError.IsNone && firstException.IsNone then
                        firstError <- Some e
                        true
                    else
                        false)
            if shouldCancel then cancel ()

        let tryRecordException ex =
            let shouldCancel =
                lock stateGate (fun () ->
                    if firstException.IsNone && firstError.IsNone then
                        firstException <- Some ex
                        true
                    else
                        false)
            if shouldCancel then cancel ()

        let hasFailure () =
            lock stateGate (fun () -> firstError.IsSome || firstException.IsSome)

        let getFirstError () =
            lock stateGate (fun () -> firstError)

        let getFirstException () =
            lock stateGate (fun () -> firstException)

        let signalCompletion () =
            lock gate (fun () ->
                match waiter with
                | Some tcs when not tcs.Task.IsCompleted ->
                    tcs.TrySetResult(()) |> ignore
                | _ -> ())

        let waitForAny () =
            async {
                let tcs = TaskCompletionSource<unit>(TaskCreationOptions.RunContinuationsAsynchronously)
                lock gate (fun () ->
                    if not queue.IsEmpty then
                        tcs.TrySetResult(()) |> ignore
                    else
                        waiter <- Some tcs)
                let! _ = Async.AwaitTask tcs.Task
                lock gate (fun () ->
                    match waiter with
                    | Some w when obj.ReferenceEquals(w, tcs) -> waiter <- None
                    | _ -> ())
            }

        let runCheck index item =
            async {
                try
                    let! res = check item
                    match res with
                    | Error e -> tryRecordError e
                    | Ok _ -> ()
                    return res
                with ex ->
                    match ex with
                    | :? OperationCanceledException when token.IsCancellationRequested || parentToken.IsCancellationRequested ->
                        ()
                    | _ -> tryRecordException ex
                    return raise ex
            }

        let startTask index =
            let computation = runCheck index itemsArray[index]
            running <- running + 1
            let task =
                try
                    Async.StartAsTask(computation, cancellationToken = token)
                with ex ->
                    running <- running - 1
                    raise ex
            task.ContinueWith(
                (fun (t: Task<Result<'b, 'e>>) ->
                    queue.Enqueue((index, t))
                    signalCompletion ()),
                CancellationToken.None,
                TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default
            ) |> ignore

        let awaitTask (task: Task<Result<'b, 'e>>) =
            async {
                try
                    let! res = Async.AwaitTask task
                    return Choice1Of2 res
                with
                | :? OperationCanceledException as oce when token.IsCancellationRequested || parentToken.IsCancellationRequested ->
                    return Choice2Of2 (Choice1Of2 oce)
                | ex ->
                    return Choice2Of2 (Choice2Of2 ex)
            }

        let processOne (index, task) =
            async {
                running <- running - 1
                let! outcome = awaitTask task
                match outcome with
                | Choice1Of2 (Ok v) ->
                    results[index] <- Some v
                | Choice1Of2 (Error _) ->
                    ()
                | Choice2Of2 (Choice1Of2 _) ->
                    if parentToken.IsCancellationRequested then
                        externalCancelled <- true
                | Choice2Of2 (Choice2Of2 _) ->
                    ()
            }

        let drainQueue () =
            async {
                let mutable item = Unchecked.defaultof<int * Task<Result<'b, 'e>>>
                let mutable go = true
                while go do
                    if queue.TryDequeue(&item) then
                        do! processOne item
                    else
                        go <- false
            }

        let drainRemaining () =
            async {
                do! drainQueue ()
                while running > 0 do
                    do! waitForAny ()
                    do! drainQueue ()
            }

        let mutable finished = false
        let mutable finalResult : Result<'b list, 'e> option = None
        let mutable finalException : exn option = None
        let mutable finalCancelled = false

        while not finished do
            do! drainQueue ()
            if parentToken.IsCancellationRequested then
                externalCancelled <- true
                cancel ()
            if hasFailure () || externalCancelled then
                do! drainRemaining ()
                if parentToken.IsCancellationRequested then
                    externalCancelled <- true
                if externalCancelled then
                    finalCancelled <- true
                else
                    match getFirstException () with
                    | Some ex -> finalException <- Some ex
                    | None ->
                        match getFirstError () with
                        | Some e -> finalResult <- Some (Error e)
                        | None -> ()
                finished <- true
            else
                let mutable startFailed = false
                while running < effectiveLimit && nextIndex < n && not startFailed && not parentToken.IsCancellationRequested && not (hasFailure ()) do
                    try
                        startTask nextIndex
                        nextIndex <- nextIndex + 1
                    with ex ->
                        tryRecordException ex
                        startFailed <- true
                if startFailed then
                    ()
                elif running = 0 then
                    if nextIndex >= n then
                        let values = results |> Array.map (fun x -> x.Value) |> Array.toList
                        finalResult <- Some (Ok values)
                        finished <- true
                else
                    do! waitForAny ()

        if finalCancelled then
            return raise (OperationCanceledException(parentToken))
        elif finalException.IsSome then
            return raise finalException.Value
        else
            return finalResult.Value
    }
