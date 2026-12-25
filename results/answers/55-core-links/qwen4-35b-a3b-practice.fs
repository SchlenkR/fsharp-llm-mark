module Solution

open System
open System.Threading

/// Runs `check` over `items`, with at most `limit` checks running at the same time.
///
/// * Items are taken from the front of the list; with a limit of 1 the checks run one
///   after the other, in the order of the list.
/// * When every check succeeds the values are returned in the order of the list.
/// * The first check that returns an Error stops the traversal: no further check starts,
///   the checks that are already running are cancelled through their cancellation token
///   and that Error is the result.
/// * If the whole computation is cancelled from outside, the running checks are cancelled too.
/// * An exception raised by a check is passed on to the caller.
///
/// Nothing runs before the returned Async is started, and every start runs all checks again.
let traverseParallel (limit: int) (check: 'a -> Async<Result<'b, 'e>>) (items: 'a list) : Async<Result<'b list, 'e>> =
    async {
        let! outerToken = Async.CancellationToken
        let limit = max 1 limit
        let itemsArr = Array.ofList items
        let n = itemsArr.Length
        let values = Array.create n (Unchecked.defaultof<'b>)
        let cts = new CancellationTokenSource()

        let! outcome =
            Async.FromContinuations
                (fun (succeed, fault, cancel) ->
                    let gate = obj ()
                    let mutable next = 0
                    let mutable running = 0
                    let mutable stopped = false
                    let mutable cancelled = false
                    let mutable completed = false
                    let mutable ctsDisposed = false
                    let mutable inCancelCallback = false
                    let mutable finalResult: Result<'b list, 'e> option = None
                    let mutable finalError: exn option = None
                    let mutable outerReg: CancellationTokenRegistration option = None

                    let disposeCts () =
                        if not ctsDisposed then
                            ctsDisposed <- true
                            cts.Dispose ()

                    let cancelChildren () =
                        if not ctsDisposed then
                            cts.Cancel ()

                    // True while the outcome is still being decided.  Callers must hold `gate`.
                    let deciding () =
                        not completed && finalResult.IsNone && finalError.IsNone && not stopped && not cancelled

                    // Marks the whole computation as cancelled and delivers the cancellation.
                    // Callers must hold `gate`.  Setting `cancelled` first keeps the cancellation
                    // callbacks that `cancelChildren` raises synchronously from re-entering.
                    let deliverCancel () =
                        cancelled <- true
                        cancelChildren ()
                        if not completed then
                            completed <- true
                            if not inCancelCallback then
                                outerReg |> Option.iter (fun r -> r.Dispose ())
                            if running = 0 then
                                disposeCts ()
                            cancel (OperationCanceledException ())

                    let rec pump () =
                        let mutable go = true
                        while go do
                            if not completed && not stopped && not cancelled && not ctsDisposed && running < limit && next < n then
                                let i = next
                                next <- next + 1
                                running <- running + 1
                                start i
                            else
                                go <- false

                    and start i =
                        let work: Async<Result<'b, 'e>> =
                            try
                                check itemsArr[i]
                            with
                                exn -> async { return raise exn }
                        Async.StartWithContinuations(
                            work,
                            (fun r -> onResult i r),
                            (fun exn -> onExn i exn),
                            (fun _ -> onChildCancelled i),
                            cts.Token)

                    and decrementAndContinue () =
                        running <- running - 1
                        if running = 0 then
                            disposeCts ()
                        if not completed then
                            tryFinish ()
                            if not completed then
                                pump ()

                    and tryFinish () =
                        if not completed then
                            if deciding () && running = 0 && next >= n then
                                finalResult <- Some (Ok (Array.toList values))
                            if (finalResult.IsSome || finalError.IsSome) && running = 0 then
                                completed <- true
                                outerReg |> Option.iter (fun r -> r.Dispose ())
                                disposeCts ()
                                match finalError with
                                | Some exn -> fault exn
                                | None -> succeed finalResult.Value

                    and onResult i r =
                        lock gate (fun () ->
                            if not completed then
                                match r with
                                | Ok v -> values[i] <- v
                                | Error e ->
                                    if deciding () then
                                        stopped <- true
                                        finalResult <- Some (Error e)
                                        cancelChildren ()
                            decrementAndContinue ())

                    and onExn i exn =
                        lock gate (fun () ->
                            if deciding () then
                                if exn :? OperationCanceledException && outerToken.IsCancellationRequested then
                                    deliverCancel ()
                                else
                                    stopped <- true
                                    finalError <- Some exn
                                    cancelChildren ()
                            decrementAndContinue ())

                    and onChildCancelled i =
                        lock gate (fun () ->
                            if deciding () then
                                deliverCancel ()
                            decrementAndContinue ())

                    let kick () =
                        lock gate (fun () ->
                            outerReg <-
                                Some(outerToken.Register(fun () ->
                                    lock gate (fun () ->
                                        if not completed then
                                            inCancelCallback <- true
                                            deliverCancel ()
                                            inCancelCallback <- false)))
                            if not completed then
                                tryFinish ()
                                if not completed then
                                    pump ())

                    kick ())
        return outcome
    }
