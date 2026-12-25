module Solution

open System
open System.Threading

type private ChildOutcome<'b, 'e> =
    | ChildOk of int * 'b
    | ChildError of int * 'e
    | ChildException of int * exn
    | ChildCancelled of int * OperationCanceledException

let traverseParallel (limit: int) (check: 'a -> Async<Result<'b, 'e>>) (items: 'a list) : Async<Result<'b list, 'e>> =
    async {
        let! parentToken = Async.CancellationToken
        use cts = CancellationTokenSource.CreateLinkedTokenSource(parentToken)
        let childToken = cts.Token
        let input = List.toArray items
        let mutable externalCancellation: unit -> unit = fun () -> ()

        use! cancellationRegistration = Async.OnCancel(fun () -> externalCancellation())

        return!
            Async.FromContinuations(fun (onSuccess, onException, onCancellation) ->
                let gate = obj ()
                let results = Array.init input.Length (fun _ -> None)
                let mutable nextIndex = 0
                let mutable active = 0
                let mutable terminal = false
                let mutable pumping = false
                let mutable pumpRequested = false

                let cancelRunning () =
                    if not childToken.IsCancellationRequested then
                        try
                            cts.Cancel()
                        with _ ->
                            ()

                let requestExternalCancellation () =
                    let cancelled = OperationCanceledException(parentToken)
                    let mutable won = false

                    lock gate (fun () ->
                        if not terminal then
                            terminal <- true
                            won <- true)

                    if won then
                        cancelRunning ()
                        onCancellation cancelled

                let handleChild (pump: unit -> unit) (childDone: bool ref) (outcome: ChildOutcome<'b, 'e>) =
                    let mutable errorResult: 'e option = None
                    let mutable exceptionResult: exn option = None
                    let mutable cancellationResult: OperationCanceledException option = None
                    let mutable successResult: 'b list option = None
                    let mutable shouldPump = false

                    lock gate (fun () ->
                        if not childDone.Value then
                            childDone.Value <- true
                            active <- active - 1

                            match outcome with
                            | _ when
                                not terminal
                                && (parentToken.IsCancellationRequested
                                    || childToken.IsCancellationRequested) ->
                                terminal <- true
                                cancellationResult <- Some (OperationCanceledException(parentToken))
                            | ChildOk (index, value) ->
                                if not terminal then
                                    results[index] <- Some value

                                    if nextIndex = input.Length && active = 0 then
                                        terminal <- true

                                        successResult <-
                                            Some (
                                                List.ofArray (
                                                    Array.map (fun value -> Option.get value) results
                                                )
                                            )
                                    else
                                        shouldPump <- true
                            | ChildError (_, error) ->
                                if not terminal then
                                    terminal <- true
                                    errorResult <- Some error
                            | ChildException (_, ex) ->
                                if not terminal then
                                    terminal <- true
                                    exceptionResult <- Some ex
                            | ChildCancelled (_, cancelled) ->
                                if not terminal then
                                    terminal <- true
                                    cancellationResult <- Some cancelled)

                    match errorResult with
                    | Some error ->
                        cancelRunning ()
                        onSuccess (Error error)
                    | None ->
                        match exceptionResult with
                        | Some ex ->
                            cancelRunning ()
                            onException ex
                        | None ->
                            match cancellationResult with
                            | Some cancelled ->
                                cancelRunning ()
                                onCancellation cancelled
                            | None ->
                                match successResult with
                                | Some values -> onSuccess (Ok values)
                                | None -> if shouldPump then pump ()

                let startOne (pump: unit -> unit) index =
                    let childDone = ref false
                    let report outcome = handleChild pump childDone outcome

                    let shouldStart =
                        lock gate (fun () ->
                            not terminal
                            && not parentToken.IsCancellationRequested
                            && not childToken.IsCancellationRequested)

                    let computation =
                        if not shouldStart then
                            report (ChildCancelled(index, OperationCanceledException(parentToken)))
                            None
                        else
                            try
                                Some (check input[index])
                            with ex ->
                                report (ChildException(index, ex))
                                None

                    match computation with
                    | None -> ()
                    | Some computation ->
                        try
                            Async.StartWithContinuations(
                                computation,
                                (fun result ->
                                    match result with
                                    | Ok value -> report (ChildOk(index, value))
                                    | Error error -> report (ChildError(index, error))),
                                (fun ex -> report (ChildException(index, ex))),
                                (fun cancelled -> report (ChildCancelled(index, cancelled))),
                                cancellationToken = childToken
                            )
                        with ex ->
                            if parentToken.IsCancellationRequested || childToken.IsCancellationRequested then
                                report (ChildCancelled(index, OperationCanceledException(parentToken)))
                            else
                                report (ChildException(index, ex))

                        // A cancelled token can win the race with StartWithContinuations.
                        if parentToken.IsCancellationRequested || childToken.IsCancellationRequested then
                            report (ChildCancelled(index, OperationCanceledException(parentToken)))

                let rec pump () =
                    let acquire =
                        lock gate (fun () ->
                            if terminal then
                                false
                            elif pumping then
                                pumpRequested <- true
                                false
                            else
                                pumping <- true
                                pumpRequested <- false
                                true)

                    if acquire then
                        let mutable finished = false

                        while not finished do
                            let mutable hasItem = false
                            let mutable index = 0

                            lock gate (fun () ->
                                pumpRequested <- false

                                if
                                    not terminal
                                    && not parentToken.IsCancellationRequested
                                    && not childToken.IsCancellationRequested
                                    && active < limit
                                    && nextIndex < input.Length
                                then
                                    index <- nextIndex
                                    nextIndex <- nextIndex + 1
                                    active <- active + 1
                                    hasItem <- true)

                            if hasItem then
                                startOne pump index
                            else
                                let mutable again = false
                                let mutable succeeded = false
                                let mutable values: 'b list option = None

                                lock gate (fun () ->
                                    if
                                        not terminal
                                        && nextIndex = input.Length
                                        && active = 0
                                        && not parentToken.IsCancellationRequested
                                        && not childToken.IsCancellationRequested
                                    then
                                        terminal <- true
                                        pumping <- false
                                        succeeded <- true

                                        values <-
                                            Some (
                                                List.ofArray (
                                                    Array.map (fun value -> Option.get value) results
                                                )
                                            )
                                    else
                                        pumping <- false

                                        if
                                            pumpRequested
                                            && not terminal
                                            && not parentToken.IsCancellationRequested
                                            && not childToken.IsCancellationRequested
                                            && active < limit
                                            && nextIndex < input.Length
                                        then
                                            pumping <- true
                                            pumpRequested <- false
                                            again <- true)

                                if succeeded then
                                    match values with
                                    | Some result -> onSuccess (Ok result)
                                    | None -> ()
                                    finished <- true
                                elif again then
                                    ()
                                else
                                    if parentToken.IsCancellationRequested || childToken.IsCancellationRequested then
                                        requestExternalCancellation ()
                                    finished <- true

                externalCancellation <- requestExternalCancellation

                if parentToken.IsCancellationRequested then
                    requestExternalCancellation ()
                else
                    pump ())
    }

// Temporary stress check.
do
    for iteration in 1 .. 20 do
        let gate = obj ()
        let mutable running = 0
        let mutable most = 0
        let mutable started = 0
        let work =
            traverseParallel 7 (fun i ->
                async {
                    lock gate (fun () ->
                        running <- running + 1
                        started <- started + 1
                        most <- max most running)
                    try
                        do! Async.Sleep((i * 37 + iteration) % 5)
                        return Ok i
                    finally
                        lock gate (fun () -> running <- running - 1)
                }) [ 0 .. 999 ]
        let result = Async.RunSynchronously(work, timeout = 10000)
        if result <> Ok [ 0 .. 999 ] then failwithf "stress result at %d" iteration
        if started <> 1000 then failwithf "stress started %d at %d" started iteration
        if most > 7 then failwithf "stress concurrency %d at %d" most iteration
    printfn "temporary stress check passed"
