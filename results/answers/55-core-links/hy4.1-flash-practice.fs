module Solution

open System
open System.Collections.Concurrent
open System.Threading
open System.Threading.Tasks

type private CheckOutcome<'b, 'e> =
    | CheckSucceeded of Result<'b, 'e>
    | CheckThrew of exn
    | CheckCancelled

type private CheckEvent<'b, 'e> =
    { Index: int
      Outcome: CheckOutcome<'b, 'e> }

type private OverallOutcome<'b, 'e> =
    | OverallResult of Result<'b list, 'e>
    | OverallException of exn
    | OverallCancellation of CancellationToken

let traverseParallel (limit: int) (check: 'a -> Async<Result<'b, 'e>>) (items: 'a list) : Async<Result<'b list, 'e>> =
    async {
        let! outerToken = Async.CancellationToken
        if outerToken.IsCancellationRequested then
            return! Async.FromContinuations<Result<'b list, 'e>>(fun (_, _, cc) -> cc (OperationCanceledException(outerToken)))
        else
            let arr = items |> List.toArray
            if arr.Length = 0 then
                return Ok []
            else
                let linked = CancellationTokenSource.CreateLinkedTokenSource(outerToken)
                let disposeGate = obj ()
                let mutable pendingChildren = 0
                let mutable disposeRequested = false
                let mutable linkedDisposed = false

                let cancelLinked () =
                    try
                        linked.Cancel()
                    with _ ->
                        ()

                let disposeLinkedNow () =
                    let shouldDispose =
                        lock disposeGate (fun () ->
                            if not linkedDisposed then
                                linkedDisposed <- true
                                true
                            else
                                false)
                    if shouldDispose then
                        linked.Dispose()

                let childCompleted () =
                    let shouldDispose =
                        lock disposeGate (fun () ->
                            if pendingChildren > 0 then
                                pendingChildren <- pendingChildren - 1
                            if disposeRequested && pendingChildren = 0 && not linkedDisposed then
                                linkedDisposed <- true
                                true
                            else
                                false)
                    if shouldDispose then
                        linked.Dispose()

                let requestEarlyDispose () =
                    cancelLinked()
                    let shouldDispose =
                        lock disposeGate (fun () ->
                            disposeRequested <- true
                            if pendingChildren = 0 && not linkedDisposed then
                                linkedDisposed <- true
                                true
                            else
                                false)
                    if shouldDispose then
                        linked.Dispose()

                let mutable normalCompletion = false
                try
                    let token = linked.Token
                    let events = ConcurrentQueue<CheckEvent<'b, 'e>>()
                    let signal = new SemaphoreSlim(0)
                    let results: 'b option array = Array.create arr.Length None
                    let mutable activeCount = 0
                    let mutable nextIndex = 0
                    let mutable overall: OverallOutcome<'b, 'e> option = None

                    let post index outcome =
                        events.Enqueue({ Index = index; Outcome = outcome })
                        signal.Release() |> ignore

                    let startChild index =
                        let computation =
                            async {
                                let! r = check arr.[index]
                                return r
                            }
                        lock disposeGate (fun () -> pendingChildren <- pendingChildren + 1)
                        try
                            Async.StartWithContinuations(
                                computation,
                                (fun r -> post index (CheckSucceeded r); childCompleted ()),
                                (fun ex -> post index (CheckThrew ex); childCompleted ()),
                                (fun oce ->
                                    if token.IsCancellationRequested then
                                        post index CheckCancelled
                                    else
                                        post index (CheckThrew oce)
                                    childCompleted ()),
                                cancellationToken = token)
                        with _ ->
                            childCompleted ()
                            reraise()
                        activeCount <- activeCount + 1

                    let startReady () =
                        while activeCount < limit && nextIndex < arr.Length && events.IsEmpty && not outerToken.IsCancellationRequested do
                            let i = nextIndex
                            nextIndex <- nextIndex + 1
                            startChild i

                    if outerToken.IsCancellationRequested then
                        overall <- Some(OverallCancellation outerToken)
                    else
                        startReady ()
                        if overall.IsNone && outerToken.IsCancellationRequested then
                            overall <- Some(OverallCancellation outerToken)

                    while overall.IsNone && activeCount > 0 do
                        try
                            do! signal.WaitAsync(outerToken) |> Async.AwaitTask
                        with :? OperationCanceledException when outerToken.IsCancellationRequested ->
                            overall <- Some(OverallCancellation outerToken)
                        let mutable keepProcessing = overall.IsNone
                        while keepProcessing && activeCount > 0 && not events.IsEmpty do
                            if outerToken.IsCancellationRequested then
                                overall <- Some(OverallCancellation outerToken)
                                keepProcessing <- false
                            else
                                let mutable evt = { Index = 0; Outcome = CheckCancelled }
                                if events.TryDequeue(&evt) then
                                    activeCount <- activeCount - 1
                                    match evt.Outcome with
                                    | CheckSucceeded (Ok value) ->
                                        results.[evt.Index] <- Some value
                                        startReady()
                                    | CheckSucceeded (Error e) ->
                                        overall <- Some(OverallResult(Error e))
                                        keepProcessing <- false
                                    | CheckThrew ex ->
                                        overall <- Some(OverallException ex)
                                        keepProcessing <- false
                                    | CheckCancelled ->
                                        let ct = if outerToken.IsCancellationRequested then outerToken else token
                                        overall <- Some(OverallCancellation ct)
                                        keepProcessing <- false
                                else
                                    keepProcessing <- false

                        if overall.IsNone && outerToken.IsCancellationRequested then
                            overall <- Some(OverallCancellation outerToken)

                    match overall with
                    | Some(OverallException ex) ->
                        return! Async.FromContinuations<Result<'b list, 'e>>(fun (_, econt, _) -> econt ex)
                    | Some(OverallCancellation ct) ->
                        return! Async.FromContinuations<Result<'b list, 'e>>(fun (_, _, cc) -> cc (OperationCanceledException(ct)))
                    | Some(OverallResult r) ->
                        return r
                    | None ->
                        normalCompletion <- true
                        return Ok(results |> Array.map Option.get |> Array.toList)
                finally
                    if normalCompletion then
                        disposeLinkedNow ()
                    else
                        requestEarlyDispose ()
    }
