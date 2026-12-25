module Solution

open System
open System.Threading
open System.Threading.Tasks

let traverseParallel (limit: int) (check: 'a -> Async<Result<'b, 'e>>) (items: 'a list) : Async<Result<'b list, 'e>> =
    async {
        if limit < 1 then
            invalidArg "limit" "The limit must be at least 1."

        let! outerToken = Async.CancellationToken
        let itemArray = List.toArray items
        let itemCount = itemArray.Length

        let computation : Async<Result<'b list, 'e>> =
            Async.FromContinuations(fun (cont, econt, ccont) ->
                let publicationCompleted =
                    TaskCompletionSource<unit>(TaskCreationOptions.RunContinuationsAsynchronously)

                let cancellation = new CancellationTokenSource()
                let gate = obj()
                let results = Array.zeroCreate<'b> itemCount
                let mutable nextIndex = 0
                let mutable successCount = 0
                let mutable finished = false

                let publish (cancelRunning: bool) (continuation: unit -> unit) =
                    if cancelRunning then
                        try
                            cancellation.Cancel()
                        with _ ->
                            ()

                    publicationCompleted.TrySetResult(()) |> ignore
                    continuation()

                let tryTakeIndex () =
                    lock gate (fun () ->
                        if finished || outerToken.IsCancellationRequested || cancellation.IsCancellationRequested || nextIndex >= itemCount then
                            None
                        else
                            let index = nextIndex
                            nextIndex <- index + 1
                            Some index)

                let tryBeginStop () =
                    lock gate (fun () ->
                        if finished || outerToken.IsCancellationRequested || cancellation.IsCancellationRequested then
                            false
                        else
                            finished <- true
                            true)

                let recordSuccess (index: int) (value: 'b) =
                    lock gate (fun () ->
                        if (not finished) && (not outerToken.IsCancellationRequested) && (not cancellation.IsCancellationRequested) then
                            results[index] <- value
                            successCount <- successCount + 1

                            if successCount = itemCount then
                                finished <- true
                                true
                            else
                                false
                        else
                            false)

                let onOuterCancelled () =
                    let shouldPublish =
                        lock gate (fun () ->
                            if finished then
                                false
                            else
                                finished <- true
                                true)

                    if shouldPublish then
                        publish true (fun () ->
                            ccont (OperationCanceledException(outerToken)))

                let registration =
                    outerToken.Register(Action(fun () -> onOuterCancelled()))

                let runCheck (index: int) : Task<Choice<Result<'b, 'e>, exn>> =
                    task {
                        try
                            let! result =
                                Async.StartAsTask(
                                    check (itemArray[index]),
                                    cancellationToken = cancellation.Token)

                            return Choice1Of2 result
                        with ex ->
                            return Choice2Of2 ex
                    }

                let worker () : Task<unit> =
                    task {
                        let mutable running = true

                        while running do
                            match tryTakeIndex () with
                            | None ->
                                running <- false
                            | Some index ->
                                let! checked = runCheck index

                                match checked with
                                | Choice1Of2 (Ok value) ->
                                    if recordSuccess index value then
                                        let result : Result<'b list, 'e> =
                                            Ok (Array.toList results)

                                        publish false (fun () -> cont result)
                                | Choice1Of2 (Error error) ->
                                    if tryBeginStop () then
                                        publish true (fun () -> cont (Error error))

                                    running <- false
                                | Choice2Of2 ex ->
                                    if tryBeginStop () then
                                        publish true (fun () -> econt ex)

                                    running <- false
                    }

                let workers : Task[] =
                    if itemCount = 0 then
                        if tryBeginStop () then
                            publish false (fun () -> cont (Ok []))

                        [||]
                    else
                        let shouldStart =
                            lock gate (fun () ->
                                (not finished) && (not outerToken.IsCancellationRequested) && (not cancellation.IsCancellationRequested))

                        if shouldStart then
                            Array.init (min limit itemCount) (fun _ -> (worker () :> Task))
                        else
                            [||]

                let allWorkers = Task.WhenAll(workers)

                let cleanup =
                    task {
                        do! publicationCompleted.Task
                        registration.Dispose()

                        try
                            do! allWorkers
                        finally
                            cancellation.Dispose()
                    }

                ignore cleanup
            )

        return! computation
    }
