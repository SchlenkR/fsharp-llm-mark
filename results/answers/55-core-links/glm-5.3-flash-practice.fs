module Solution

// traverseParallel runs up to `limit` checks concurrently over `items`.
//
//  - Results are reported in list order, no matter in which order the checks
//    finish.
//  - The first failure in time (an Error result or an exception) stops the
//    run: no further check is started and every check that is still running
//    is cancelled through its cancellation token. That failure is then
//    reported to the caller; an exception is passed on as an exception.
//  - Cancelling the token the computation was started with cancels all
//    running checks as well and ends the whole computation as cancelled.
//  - Nothing runs before the returned async is started and every start runs
//    all checks again, since all state is created inside the async body.

open System
open System.Threading

/// How a single check ended.
type private Outcome<'b, 'e> =
    | Done of Result<'b, 'e>
    | Raised of exn
    | Cancelled

/// The first failure of a run, if any.
type private Stop<'e> =
    | Err of 'e
    | Exn of exn

let traverseParallel (limit: int) (check: 'a -> Async<Result<'b, 'e>>) (items: 'a list) : Async<Result<'b list, 'e>> =
    async {
        let limit = max 1 limit
        let items = Array.ofList items
        let n = items.Length
        let workerCount = min limit n

        let results = Array.zeroCreate<'b> n
        let gate = obj ()
        let mutable next = 0
        let mutable finished = 0
        let mutable stopped = false
        let mutable firstFailure : Stop<'e> option = None
        let mutable joined = false
        let mutable finish : (unit -> unit) = fun () -> ()

        let! outerCt = Async.CancellationToken

        // The checks run under a token linked to the caller's token, so a
        // failure can stop the running checks without cancelling the caller.
        let cts = CancellationTokenSource.CreateLinkedTokenSource outerCt
        let childToken = cts.Token

        // Stop taking new items and cancel the checks that are still running.
        let stop () =
            lock gate (fun () -> stopped <- true)
            try cts.Cancel () with _ -> ()

        // Record the first failure (later failures are ignored) and stop.
        let failWith (failure: Stop<'e>) =
            lock gate (fun () ->
                if firstFailure.IsNone then firstFailure <- Some failure
                stopped <- true)
            try cts.Cancel () with _ -> ()

        // Run one check under the linked token and classify how it ended.
        let runOne (item: 'a) : Async<Outcome<'b, 'e>> =
            Async.FromContinuations(fun (cont, _, _) ->
                if childToken.IsCancellationRequested then
                    cont Cancelled
                else
                    try
                        Async.StartWithContinuations(
                            check item,
                            (fun r -> cont (Done r)),
                            (fun exn -> cont (Raised exn)),
                            (fun _ -> cont Cancelled),
                            cancellationToken = childToken)
                    with exn ->
                        cont (Raised exn))

        // Each worker takes the next item from the front until the run is
        // stopped or the items are used up, and runs one check at a time.
        let worker =
            async {
                let mutable more = true
                while more do
                    let taken =
                        lock gate (fun () ->
                            if stopped then None
                            elif next < n then
                                let i = next
                                next <- i + 1
                                Some i
                            else None)
                    match taken with
                    | Some i ->
                        let go = lock gate (fun () -> not stopped)
                        if go then
                            let! outcome = runOne items[i]
                            match outcome with
                            | Done (Ok v) -> results[i] <- v
                            | Done (Error e) ->
                                failWith (Err e)
                                more <- false
                            | Raised exn ->
                                failWith (Exn exn)
                                more <- false
                            | Cancelled ->
                                if childToken.IsCancellationRequested then
                                    more <- false
                                else
                                    // The check cancelled itself; end the run.
                                    failWith (Exn (OperationCanceledException childToken))
                                    more <- false
                    | None ->
                        more <- false
            }

        let workerDone () =
            let allDone =
                lock gate (fun () ->
                    finished <- finished + 1
                    finished = workerCount)
            if allDone then finish ()

        let workerJob =
            async {
                try
                    do! worker
                with exn ->
                    failWith (Exn exn)
                workerDone ()
            }

        // Wait for the workers; resolve with the caller's cancellation, the
        // first failure or the collected results, whichever comes first.
        let! result =
            Async.FromContinuations(fun (cont, econt, ccont) ->
                let reg =
                    outerCt.Register(fun () ->
                        let first =
                            lock gate (fun () ->
                                if joined then false
                                else
                                    joined <- true
                                    true)
                        if first then
                            stop ()
                            ccont (OperationCanceledException outerCt))
                finish <- fun () ->
                    let first, failure =
                        lock gate (fun () ->
                            if joined then (false, None)
                            else
                                joined <- true
                                (true, firstFailure))
                    reg.Dispose ()
                    if first then
                        match failure with
                        | Some (Exn e) -> econt e
                        | Some (Err e) -> cont (Error e)
                        | None -> cont (Ok (List.ofArray results))
                for _ in 1..workerCount do
                    Async.Start(workerJob, cancellationToken = outerCt)
                if workerCount = 0 then finish ())

        return result
    }
