module Solution

open System
open System.Threading

let traverseParallel (limit: int) (check: 'a -> Async<Result<'b, 'e>>) (items: 'a list) : Async<Result<'b list, 'e>> =
    async {
        let! ct = Async.CancellationToken
        let arr = List.toArray items
        let n = arr.Length
        if n = 0 then
            return Ok []
        else
            return! Async.FromContinuations(fun (ok, err, cancel) ->
                let gate = obj()
                let results = Array.create n Unchecked.defaultof<'b>
                let mutable nextIndex = 0
                let mutable running = 0
                let mutable finished = false
                let mutable pumping = false
                let mutable deferring = false
                let deferred = ResizeArray<(unit -> unit)>()
                let mutable disposed = false
                let mutable cancelling = false
                let mutable registrationOpt : CancellationTokenRegistration option = None
                let cts = new CancellationTokenSource()

                let maybeDispose () =
                    let should =
                        lock gate (fun () ->
                            if not disposed && finished && running = 0 && not cancelling then
                                disposed <- true
                                true
                            else false)
                    if should then
                        match registrationOpt with
                        | Some r -> try r.Dispose() with _ -> ()
                        | None -> ()
                        try cts.Dispose() with _ -> ()

                let cancelCts () =
                    lock gate (fun () -> cancelling <- true)
                    try
                        try cts.Cancel() with _ -> ()
                    finally
                        lock gate (fun () -> cancelling <- false)

                let dispatch (action: unit -> unit) =
                    let runNow =
                        lock gate (fun () ->
                            if deferring then
                                deferred.Add action
                                false
                            else true)
                    if runNow then action()

                let completeCancel (oce: OperationCanceledException) =
                    let action =
                        lock gate (fun () ->
                            if not finished then
                                finished <- true
                                fun () ->
                                    cancelCts()
                                    maybeDispose()
                                    cancel oce
                            else
                                fun () -> maybeDispose())
                    dispatch action

                let reg = ct.Register(fun () -> completeCancel (OperationCanceledException(ct)))
                lock gate (fun () -> registrationOpt <- Some reg)
                let alreadyDisposed = lock gate (fun () -> disposed)
                if alreadyDisposed then
                    try reg.Dispose() with _ -> ()

                let rec pump () =
                    let entered =
                        lock gate (fun () ->
                            if pumping then false
                            else
                                pumping <- true
                                true)
                    if entered then
                        let mutable continueLoop = true
                        while continueLoop do
                            lock gate (fun () ->
                                if finished then
                                    pumping <- false
                                    continueLoop <- false
                                elif running < limit && nextIndex < n then
                                    let idx = nextIndex
                                    nextIndex <- nextIndex + 1
                                    running <- running + 1
                                    deferring <- true
                                    try
                                        startCheck idx arr.[idx]
                                    finally
                                        deferring <- false
                                else
                                    pumping <- false
                                    continueLoop <- false)
                            let actions : (unit -> unit) list =
                                lock gate (fun () ->
                                    if deferred.Count = 0 then []
                                    else
                                        let a = deferred.ToArray() |> Array.toList
                                        deferred.Clear()
                                        a)
                            for action in actions do action()
                        let actions : (unit -> unit) list =
                            lock gate (fun () ->
                                if deferred.Count = 0 then []
                                else
                                    let a = deferred.ToArray() |> Array.toList
                                    deferred.Clear()
                                    a)
                        for action in actions do action()
                and startCheck idx item =
                    let onSuccess (res: Result<'b, 'e>) =
                        let action =
                            lock gate (fun () ->
                                running <- running - 1
                                if not finished then
                                    match res with
                                    | Ok v ->
                                        results.[idx] <- v
                                        if running = 0 && nextIndex = n then
                                            finished <- true
                                            fun () ->
                                                maybeDispose()
                                                ok (Ok (Array.toList results))
                                        else
                                            fun () -> pump()
                                    | Error e ->
                                        finished <- true
                                        fun () ->
                                            cancelCts()
                                            maybeDispose()
                                            ok (Error e)
                                else
                                    fun () -> maybeDispose())
                        dispatch action
                    let onError (ex: exn) =
                        let action =
                            lock gate (fun () ->
                                running <- running - 1
                                if not finished then
                                    finished <- true
                                    fun () ->
                                        cancelCts()
                                        maybeDispose()
                                        err ex
                                else
                                    fun () -> maybeDispose())
                        dispatch action
                    let onCancel (oce: OperationCanceledException) =
                        let action =
                            lock gate (fun () ->
                                running <- running - 1
                                if not finished then
                                    finished <- true
                                    fun () ->
                                        cancelCts()
                                        maybeDispose()
                                        cancel oce
                                else
                                    fun () -> maybeDispose())
                        dispatch action
                    try
                        let comp = check item
                        Async.StartWithContinuations(comp, onSuccess, onError, onCancel, cts.Token)
                    with ex ->
                        onError ex

                pump()
            )
    }
