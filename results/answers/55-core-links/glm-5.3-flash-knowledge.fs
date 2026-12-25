module Solution

open System
open System.Threading
open System.Threading.Tasks

/// Runs <c>check</c> over every item with at most <c>limit</c> checks in flight at any
/// time. Items are taken from the front of the list. The first failure (in time order)
/// stops further starts, cancels all running checks through their cancellation token and
/// becomes the result. Exceptions from checks are passed on to the caller. External
/// cancellation of the whole computation cancels the running checks as well.
let traverseParallel (limit: int) (check: 'a -> Async<Result<'b, 'e>>) (items: 'a list) : Async<Result<'b list, 'e>> =
    // The limit is at least 1; be defensive anyway.
    let limit = max 1 limit

    async {
        let! outerToken = Async.CancellationToken

        let items = Array.ofList items
        let count = items.Length

        // Cancelling the outer token cancels every running check; a failing check
        // additionally cancels the group so no further work keeps running.
        let groupCts = CancellationTokenSource.CreateLinkedTokenSource(outerToken)
        let gate = obj ()
        let results : 'b option[] = Array.create count None
        let mutable nextIndex = 0        // number of checks started so far
        let mutable finishedCount = 0    // number of started checks that reached a terminal state
        let mutable failure : Choice<exn, 'e> option = None // first failure in time order
        let mutable delivered = false

        let tcs =
            TaskCompletionSource<Choice<Result<'b list, 'e>, exn>>(
                TaskCreationOptions.RunContinuationsAsynchronously)

        // Belt and braces: make sure the await below turns into cancellation even if the
        // scheduler is stuck waiting on a check that ignores its token.
        use _cancelGuard = outerToken.Register(fun () -> tcs.TrySetCanceled() |> ignore)

        // Assigned to the scheduler below before any check is started.
        let mutable pump = (fun () -> ())

        let onSuccess (_i: int) (v: 'b) =
            lock gate (fun () ->
                results.[_i] <- Some v
                finishedCount <- finishedCount + 1)
            pump ()

        let onError (_i: int) (e: 'e) =
            lock gate (fun () ->
                if failure.IsNone then failure <- Some (Choice2Of2 e)
                finishedCount <- finishedCount + 1)
            groupCts.Cancel()
            pump ()

        let onException (_i: int) (exn: exn) =
            lock gate (fun () ->
                if failure.IsNone then failure <- Some (Choice1Of2 exn)
                finishedCount <- finishedCount + 1)
            groupCts.Cancel()
            pump ()

        let onCancelled (_i: int) (oce: OperationCanceledException) =
            lock gate (fun () ->
                // A cancellation that is not caused by a failure or by the outer token is
                // treated like any other exception escaping the check.
                if failure.IsNone && not outerToken.IsCancellationRequested then
                    failure <- Some (Choice1Of2 oce)
                finishedCount <- finishedCount + 1)
            pump ()

        let startCheck (i: int) : bool =
            try
                Async.StartWithContinuations(
                    check items.[i],
                    onSuccess i,
                    onException i,
                    onCancelled i,
                    groupCts.Token)
                true
            with exn ->
                // The check failed before even producing its computation.
                lock gate (fun () ->
                    if failure.IsNone then failure <- Some (Choice1Of2 exn)
                    finishedCount <- finishedCount + 1)
                groupCts.Cancel()
                false

        // Single scheduler step: under the lock decide whether to deliver the final
        // result or to start the next item from the front of the list, then act outside
        // the lock. Repeats while it keeps making progress.
        let pumpImpl () =
            let mutable keepGoing = true
            while keepGoing do
                keepGoing <- false
                let mutable toStart = -1
                let mutable outcome : Choice<Result<'b list, 'e>, exn> option = None
                lock gate (fun () ->
                    if not delivered then
                        if outerToken.IsCancellationRequested then
                            // The whole computation is being cancelled from outside; the
                            // awaiting computation will observe the cancellation.
                            ()
                        elif failure.IsSome then
                            // No further check starts; wait until every started check has
                            // finished (the running ones were cancelled), then deliver.
                            if finishedCount = nextIndex then
                                delivered <- true
                                outcome <-
                                    Some (
                                        match failure.Value with
                                        | Choice1Of2 exn -> Choice2Of2 exn
                                        | Choice2Of2 e -> Choice1Of2 (Error e))
                        elif finishedCount = count then
                            delivered <- true
                            outcome <-
                                Some (Choice1Of2 (Ok (Array.map Option.get results |> Array.toList)))
                        elif nextIndex < count && nextIndex - finishedCount < limit then
                            toStart <- nextIndex
                            nextIndex <- nextIndex + 1)
                match outcome with
                | Some oc ->
                    groupCts.Dispose()
                    tcs.TrySetResult(oc) |> ignore
                | None when toStart >= 0 ->
                    if startCheck toStart then keepGoing <- true else keepGoing <- true
                | None -> ()

        pump <- pumpImpl

        // Fill the window; a single pass starts up to `limit` checks (or delivers for an
        // empty list).
        pump ()

        let! outcome = Async.AwaitTask tcs.Task

        match outcome with
        | Choice1Of2 result -> return result
        | Choice2Of2 exn -> return (raise exn)
    }
