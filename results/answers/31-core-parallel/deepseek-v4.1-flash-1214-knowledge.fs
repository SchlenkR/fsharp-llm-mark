module Solution

open System
open System.Threading

let traverseParallel (limit: int) (check: 'a -> Async<Result<'b, 'e>>) (items: 'a list) : Async<Result<'b list, 'e>> =
    async {
        let! ct = Async.CancellationToken
        return! Async.FromContinuations(fun (cont, econt, ccont) ->
            let arr = List.toArray items
            let n = arr.Length
            if n = 0 then
                cont (Ok [])
            else
                let cts = CancellationTokenSource.CreateLinkedTokenSource(ct)
                let results = Array.zeroCreate<'b> n
                let mutable nextIndex = 0
                let mutable active = 0
                let mutable completed = 0
                let mutable finished = false
                let mutable pumping = false
                let mutable pumpAgain = false
                let lockObj = obj()

                let wrappedCcont (oce: OperationCanceledException) =
                    let shouldFinish =
                        lock lockObj (fun () ->
                            if finished then false
                            else
                                finished <- true
                                true)
                    if shouldFinish then
                        try cts.Cancel() with _ -> ()
                        ccont oce

                let rec pump () =
                    let mutable continuePumping = true
                    while continuePumping do
                        let doPump =
                            lock lockObj (fun () ->
                                if pumping then
                                    pumpAgain <- true
                                    false
                                else
                                    pumping <- true
                                    true)
                        if doPump then
                            try
                                let mutable more = true
                                while more do
                                    let next =
                                        lock lockObj (fun () ->
                                            if finished || active >= limit || nextIndex >= n then
                                                None
                                            else
                                                let idx = nextIndex
                                                nextIndex <- nextIndex + 1
                                                active <- active + 1
                                                Some idx)
                                    match next with
                                    | None -> more <- false
                                    | Some idx ->
                                        let item = arr.[idx]
                                        Async.StartWithContinuations(
                                            check item,
                                            (fun res -> onResult idx res),
                                            (fun ex -> onException idx ex),
                                            (fun oce -> onCancelled idx oce),
                                            cts.Token
                                        )
                            finally
                                lock lockObj (fun () -> pumping <- false)
                            let again =
                                lock lockObj (fun () ->
                                    let a = pumpAgain
                                    pumpAgain <- false
                                    a)
                            if not again then continuePumping <- false
                        else
                            continuePumping <- false

                and onResult idx (res: Result<'b, 'e>) =
                    match res with
                    | Ok v ->
                        let shouldFinish =
                            lock lockObj (fun () ->
                                if finished then false
                                else
                                    results.[idx] <- v
                                    active <- active - 1
                                    completed <- completed + 1
                                    if completed = n then
                                        finished <- true
                                        true
                                    else
                                        false)
                        if shouldFinish then
                            cont (Ok (List.ofArray results))
                        else
                            pump ()
                    | Error e ->
                        let shouldFinish =
                            lock lockObj (fun () ->
                                if finished then false
                                else
                                    finished <- true
                                    true)
                        if shouldFinish then
                            try cts.Cancel() with _ -> ()
                            cont (Error e)

                and onException idx (ex: exn) =
                    let shouldFinish =
                        lock lockObj (fun () ->
                            if finished then false
                            else
                                finished <- true
                                true)
                    if shouldFinish then
                        try cts.Cancel() with _ -> ()
                        econt ex

                and onCancelled idx (oce: OperationCanceledException) =
                    wrappedCcont oce

                pump ()
        )
    }
