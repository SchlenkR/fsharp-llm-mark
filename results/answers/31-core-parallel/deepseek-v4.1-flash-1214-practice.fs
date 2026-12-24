module Solution

open System
open System.Threading
open System.Threading.Tasks

let traverseParallel (limit: int) (check: 'a -> Async<Result<'b, 'e>>) (items: 'a list) : Async<Result<'b list, 'e>> =
    async {
        let! ct = Async.CancellationToken
        ct.ThrowIfCancellationRequested()

        let limit = max 1 limit
        let arr = List.toArray items
        let n = arr.Length

        if n = 0 then
            return Ok []
        else
            use cts = CancellationTokenSource.CreateLinkedTokenSource(ct)

            let gate = obj()
            let results = Array.create n Unchecked.defaultof<'b>
            let mutable nextIndex = 0
            let mutable active = 0
            let mutable firstFailure : Choice<'e, exn> option = None
            let mutable signal = TaskCompletionSource<unit>(TaskCreationOptions.RunContinuationsAsynchronously)

            let notify () =
                signal.TrySetResult(()) |> ignore

            let cancelAll () =
                try
                    cts.Cancel()
                with _ ->
                    ()

            let complete idx (result: Result<'b, 'e>) =
                let shouldCancel =
                    lock gate (fun () ->
                        active <- active - 1

                        let c =
                            match result with
                            | Ok v ->
                                results.[idx] <- v
                                false
                            | Error e ->
                                if firstFailure.IsNone then
                                    firstFailure <- Some (Choice1Of2 e)
                                    true
                                else
                                    false

                        notify ()
                        c)

                if shouldCancel then
                    cancelAll ()

            let failExn (ex: exn) =
                let shouldCancel =
                    lock gate (fun () ->
                        active <- active - 1

                        let c =
                            if firstFailure.IsNone then
                                firstFailure <- Some (Choice2Of2 ex)
                                true
                            else
                                false

                        notify ()
                        c)

                if shouldCancel then
                    cancelAll ()

            let cancelled () =
                lock gate (fun () ->
                    active <- active - 1
                    notify ())

            let startChild idx =
                let childAsync =
                    async {
                        let shouldRun =
                            lock gate (fun () ->
                                firstFailure.IsNone
                                && not ct.IsCancellationRequested
                                && not cts.IsCancellationRequested)

                        if not shouldRun then
                            cancelled ()
                        else
                            try
                                let! res = check arr.[idx]
                                complete idx res
                            with
                            | :? OperationCanceledException when cts.IsCancellationRequested || ct.IsCancellationRequested ->
                                cancelled ()
                            | ex ->
                                failExn ex
                    }

                try
                    Async.StartImmediate(childAsync, cts.Token)
                with
                | :? OperationCanceledException when cts.IsCancellationRequested || ct.IsCancellationRequested ->
                    cancelled ()
                | ex ->
                    failExn ex

            let tryStart () =
                let mutable idx = -1

                lock gate (fun () ->
                    if firstFailure.IsNone
                       && not ct.IsCancellationRequested
                       && not cts.IsCancellationRequested
                       && nextIndex < n
                       && active < limit then
                        idx <- nextIndex
                        nextIndex <- nextIndex + 1
                        active <- active + 1)

                if idx >= 0 then
                    startChild idx
                    true
                else
                    false

            let rec loop () =
                async {
                    let mutable keepStarting = true

                    while keepStarting do
                        keepStarting <- tryStart ()

                    let mutable waitTask : Task = null
                    let mutable finished = false

                    lock gate (fun () ->
                        if active = 0 && (nextIndex >= n || firstFailure.IsSome || ct.IsCancellationRequested) then
                            finished <- true
                        else
                            waitTask <- signal.Task)

                    if finished then
                        ct.ThrowIfCancellationRequested()

                        match firstFailure with
                        | Some (Choice1Of2 e) -> return Error e
                        | Some (Choice2Of2 ex) -> return raise ex
                        | None -> return Ok (List.ofArray results)
                    else
                        let! _ = Async.AwaitTask waitTask

                        lock gate (fun () ->
                            if signal.Task.IsCompleted then
                                signal <- TaskCompletionSource<unit>(TaskCreationOptions.RunContinuationsAsynchronously))

                        return! loop ()
                }

            return! loop ()
    }
