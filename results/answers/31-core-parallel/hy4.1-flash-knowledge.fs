module Solution

open System
open System.Threading
open System.Threading.Tasks

type private ChildOutcome<'T, 'E> =
    | ChildOk of 'T
    | ChildError of 'E
    | ChildException of exn
    | ChildCanceled

let traverseParallel (limit: int) (check: 'a -> Async<Result<'b, 'e>>) (items: 'a list) : Async<Result<'b list, 'e>> =
    async {
        let! outerToken = Async.CancellationToken
        let arr = List.toArray items
        let n = arr.Length

        if n = 0 then
            return Ok []
        else
            let effectiveLimit = max 1 limit
            let cts = new CancellationTokenSource()
            let tcs = TaskCompletionSource<Result<'b list, 'e>>(TaskCreationOptions.RunContinuationsAsynchronously)
            let values: 'b array = Array.zeroCreate n
            let childFinished = Array.create n false

            let stateGate = obj()
            let startGate = obj()

            let mutable nextIndex = 0
            let mutable active = 0
            let mutable completedOk = 0
            let mutable stopped = false
            let mutable terminal = false
            let mutable canceling = false
            let mutable ctsDisposed = false
            let mutable outerRegistration: CancellationTokenRegistration option = None
            let mutable pending: Choice<Result<'b list, 'e>, exn> option = None
            let mutable delivered = false
            let mutable pumping = false

            let maybeDispose () =
                let shouldDispose, registration =
                    lock stateGate (fun () ->
                        if stopped && active = 0 && not canceling && not ctsDisposed then
                            ctsDisposed <- true
                            true, outerRegistration
                        else
                            false, None)

                if shouldDispose then
                    match registration with
                    | Some reg ->
                        try reg.Unregister() |> ignore with _ -> ()
                    | None -> ()
                    try cts.Dispose() with _ -> ()

            let cancelChildren () =
                let shouldCancel =
                    lock stateGate (fun () ->
                        if ctsDisposed || cts.IsCancellationRequested || canceling then
                            false
                        else
                            canceling <- true
                            true)

                if shouldCancel then
                    try cts.Cancel() with _ -> ()
                    lock stateGate (fun () -> canceling <- false)

            let deliverTerminal () =
                lock startGate (fun () ->
                    let outcome =
                        lock stateGate (fun () ->
                            if delivered || pending.IsNone then
                                None
                            else
                                delivered <- true
                                pending)

                    match outcome with
                    | None -> ()
                    | Some (Choice1Of2 result) ->
                        match result with
                        | Error _ -> cancelChildren()
                        | Ok _ -> ()
                        tcs.TrySetResult result |> ignore
                        maybeDispose()
                    | Some (Choice2Of2 ex) ->
                        cancelChildren()
                        tcs.TrySetException ex |> ignore
                        maybeDispose())

            let onOuterCancel () =
                let shouldCancel =
                    lock stateGate (fun () ->
                        stopped <- true
                        if ctsDisposed || cts.IsCancellationRequested || canceling then
                            false
                        else
                            canceling <- true
                            true)

                if shouldCancel then
                    try cts.Cancel() with _ -> ()
                    lock stateGate (fun () -> canceling <- false)

                maybeDispose()

            let rec requestPump () =
                let shouldPump =
                    lock startGate (fun () ->
                        if pumping then
                            false
                        else
                            pumping <- true
                            true)

                if shouldPump then
                    try
                        pumpLoop ()
                    finally
                        lock startGate (fun () -> pumping <- false)

            and pumpLoop () =
                let mutable keepGoing = true
                while keepGoing do
                    keepGoing <-
                        lock startGate (fun () ->
                            if stopped
                               || terminal
                               || outerToken.IsCancellationRequested
                               || nextIndex >= n
                               || active >= effectiveLimit
                               || ctsDisposed
                               || cts.IsCancellationRequested then
                                pumping <- false
                                false
                            else
                                startOneCore ())

            and startOneCore () =
                let idx =
                    lock stateGate (fun () ->
                        let i = nextIndex
                        nextIndex <- nextIndex + 1
                        active <- active + 1
                        i)

                let computationOrEx =
                    try Choice1Of2 (check arr.[idx])
                    with ex -> Choice2Of2 ex

                match computationOrEx with
                | Choice2Of2 ex ->
                    completeChild idx (ChildException ex)
                    true

                | Choice1Of2 computation ->
                    let canStart =
                        lock stateGate (fun () ->
                            not stopped
                            && not terminal
                            && not outerToken.IsCancellationRequested
                            && not ctsDisposed
                            && not cts.IsCancellationRequested)

                    if not canStart then
                        completeChild idx ChildCanceled
                        true
                    else
                        let guarded =
                            async {
                                try
                                    let! result = computation
                                    match result with
                                    | Ok value -> completeChild idx (ChildOk value)
                                    | Error error -> completeChild idx (ChildError error)
                                with ex ->
                                    completeChild idx (ChildException ex)
                            }

                        let startOutcome =
                            try
                                let cancellable = Async.TryCancelled(guarded, fun () -> completeChild idx ChildCanceled)
                                Async.StartImmediate(cancellable, cancellationToken = cts.Token)
                                None
                            with ex ->
                                Some ex

                        match startOutcome with
                        | Some ex ->
                            completeChild idx (ChildException ex)
                        | None ->
                            let shouldCancelNow =
                                lock stateGate (fun () ->
                                    not childFinished.[idx] && not ctsDisposed && cts.IsCancellationRequested)

                            if shouldCancelNow then
                                completeChild idx ChildCanceled

                        true

            and completeChild (idx: int) (outcome: ChildOutcome<'b, 'e>) =
                let deliver, shouldPump =
                    lock stateGate (fun () ->
                        if childFinished.[idx] then
                            false, false
                        else
                            childFinished.[idx] <- true
                            active <- active - 1

                            match outcome with
                            | ChildOk value ->
                                values.[idx] <- value
                                completedOk <- completedOk + 1

                                if completedOk = n && pending.IsNone && not outerToken.IsCancellationRequested then
                                    pending <- Some(Choice1Of2(Ok(values |> Array.toList)))
                                    terminal <- true
                                    stopped <- true
                                    true, false
                                else
                                    if outerToken.IsCancellationRequested then
                                        stopped <- true

                                    let shouldPump =
                                        not stopped
                                        && not terminal
                                        && not outerToken.IsCancellationRequested
                                        && not ctsDisposed
                                        && not cts.IsCancellationRequested
                                        && active < effectiveLimit
                                        && nextIndex < n

                                    false, shouldPump

                            | ChildError error ->
                                if pending.IsNone && not outerToken.IsCancellationRequested then
                                    pending <- Some(Choice1Of2(Error error))
                                    terminal <- true
                                    stopped <- true
                                    true, false
                                else
                                    if outerToken.IsCancellationRequested then
                                        stopped <- true

                                    false, false

                            | ChildException ex ->
                                if pending.IsNone && not outerToken.IsCancellationRequested then
                                    pending <- Some(Choice2Of2 ex)
                                    terminal <- true
                                    stopped <- true
                                    true, false
                                else
                                    if outerToken.IsCancellationRequested then
                                        stopped <- true

                                    false, false

                            | ChildCanceled ->
                                if pending.IsNone
                                   && not stopped
                                   && not terminal
                                   && not outerToken.IsCancellationRequested
                                   && not ctsDisposed
                                   && not cts.IsCancellationRequested then
                                    pending <- Some(Choice2Of2(OperationCanceledException("The check was cancelled.")))
                                    terminal <- true
                                    stopped <- true
                                    true, false
                                else
                                    let shouldPump =
                                        not stopped
                                        && not terminal
                                        && not outerToken.IsCancellationRequested
                                        && not ctsDisposed
                                        && not cts.IsCancellationRequested
                                        && active < effectiveLimit
                                        && nextIndex < n

                                    false, shouldPump)

                if deliver then
                    match outcome with
                    | ChildOk _ -> ()
                    | _ -> cancelChildren()

                    deliverTerminal()
                elif shouldPump then
                    requestPump()
                elif stopped && active = 0 then
                    maybeDispose()

            let reg = outerToken.Register(Action(fun () -> onOuterCancel()))
            let alreadyDisposed =
                lock stateGate (fun () ->
                    outerRegistration <- Some reg
                    ctsDisposed)

            if alreadyDisposed then
                try reg.Unregister() |> ignore with _ -> ()

            if outerToken.IsCancellationRequested then
                onOuterCancel()

            if not stopped && not cts.IsCancellationRequested then
                requestPump()

            try
                return! Async.AwaitTask tcs.Task
            finally
                lock startGate (fun () ->
                    lock stateGate (fun () -> stopped <- true)
                    cancelChildren()
                    maybeDispose())
        }
