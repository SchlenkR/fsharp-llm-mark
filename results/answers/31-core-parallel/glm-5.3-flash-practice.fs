module Solution

open System
open System.Threading

let traverseParallel (limit: int) (check: 'a -> Async<Result<'b,'e>>) (items: 'a list) : Async<Result<'b list,'e>> =
    async {
        let! ct = Async.CancellationToken
        return!
            Async.FromContinuations(fun (okC, exnC, cancelC) ->
                let items = Array.ofList items
                let n = items.Length
                let results = Array.zeroCreate<'b> n
                let gate = obj ()
                let mutable next = 0
                let mutable err = None
                let mutable exc : exn option = None
                let mutable remaining = n
                let mutable finished = false
                let mutable active = 0
                let mutable outcome : Choice<Result<'b list,'e>, exn, OperationCanceledException> option = None
                let cts = CancellationTokenSource.CreateLinkedTokenSource(ct)

                let dispatch () =
                    match outcome with
                    | Some (Choice1Of3 r) -> okC r
                    | Some (Choice2Of3 e) -> exnC e
                    | Some (Choice3Of3 oce) -> cancelC oce
                    | None -> ()

                let signal o =
                    let fire =
                        lock gate (fun () ->
                            if outcome.IsNone then
                                outcome <- Some o
                                finished <- true
                                try cts.Cancel() with _ -> ()
                                true
                            else false)
                    if fire then dispatch ()

                let finishFromState () =
                    let o =
                        lock gate (fun () ->
                            if outcome.IsNone && (finished || active = 0) then
                                if finished then
                                    if exc.IsSome then Some (Choice2Of3 exc.Value)
                                    elif err.IsSome then Some (Choice1Of3 (Error err.Value))
                                    else Some (Choice1Of3 (Ok (List.ofArray results)))
                                elif ct.IsCancellationRequested then
                                    Some (Choice3Of3 (OperationCanceledException("The operation was canceled.")))
                                else
                                    None
                            else None)
                    match o with
                    | Some o -> signal o
                    | None -> ()

                let worker () = async {
                    let mutable go = true
                    while go do
                        let idx =
                            lock gate (fun () ->
                                if finished || next >= n then -1
                                else
                                    let i = next
                                    next <- next + 1
                                    i)
                        if idx < 0 then
                            go <- false
                        else
                            try
                                let! r = check items[idx]
                                let stop =
                                    lock gate (fun () ->
                                        if finished then true
                                        else
                                            match r with
                                            | Ok v ->
                                                results[idx] <- v
                                                remaining <- remaining - 1
                                                if remaining = 0 then finished <- true
                                                finished
                                            | Error e ->
                                                err <- Some e
                                                finished <- true
                                                finished)
                                if stop then finishFromState ()
                            with
                            | :? OperationCanceledException when cts.IsCancellationRequested ->
                                go <- false
                            | e ->
                                let stop =
                                    lock gate (fun () ->
                                        if finished then false
                                        else
                                            exc <- Some e
                                            finished <- true
                                            true)
                                if stop then finishFromState ()
                }

                let runWorker () = async {
                    try
                        do! worker ()
                    finally
                        let fire =
                            lock gate (fun () ->
                                active <- active - 1
                                active = 0 && outcome.IsNone && not finished)
                        if fire then finishFromState ()
                }

                let workerCount = max 1 (min limit n)
                for _ in 1..workerCount do
                    lock gate (fun () -> active <- active + 1)
                    Async.Start(runWorker (), cts.Token)

                finishFromState ()
            )
    }
