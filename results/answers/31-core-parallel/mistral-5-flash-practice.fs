module Solution

open System
open System.Threading

type private TraverseEvent<'b, 'e> =
    | Completed of index: int * result: Result<'b, 'e>
    | Faulted of index: int * error: exn
    | Cancelled of index: int * error: OperationCanceledException
    | ExternalCancellation

let traverseParallel (limit: int) (check: 'a -> Async<Result<'b, 'e>>) (items: 'a list) : Async<Result<'b list, 'e>> =
    async {
        let! parentToken = Async.CancellationToken
        use cts = new CancellationTokenSource()
        let input = List.toArray items

        return! Async.FromContinuations(fun (onSuccess, onError, onCancel) ->
            let gate = obj ()
            let results = Array.zeroCreate<'b> input.Length
            let mutable next = 0
            let mutable running = 0
            let mutable stopRequested = false
            let mutable outcome: Choice<'e, exn, OperationCanceledException> option = None
            let mutable registration = Unchecked.defaultof<CancellationTokenRegistration>

            let worker = new MailboxProcessor<TraverseEvent<'b, 'e>>(fun inbox ->
                async {
                    let claimOutcome value =
                        lock gate (fun () ->
                            stopRequested <- true
                            if outcome.IsNone then
                                outcome <- Some value)

                    let markStopped () =
                        lock gate (fun () -> stopRequested <- true)

                    let isStopped () =
                        lock gate (fun () -> stopRequested)

                    let finish () =
                        let finalOutcome = lock gate (fun () -> outcome)
                        registration.Dispose()
                        if parentToken.IsCancellationRequested then
                            onCancel (OperationCanceledException(parentToken))
                        else
                            match finalOutcome with
                            | Some (Choice1Of3 error) -> onSuccess (Error error)
                            | Some (Choice2Of3 ex) -> onError ex
                            | Some (Choice3Of3 ex) -> onCancel ex
                            | None when isStopped () -> onCancel (OperationCanceledException())
                            | None -> onSuccess (Ok (Array.toList results))

                    let rec startNext () =
                        let mutable synchronousError = None
                        lock gate (fun () ->
                            if not stopRequested
                               && not cts.IsCancellationRequested
                               && not parentToken.IsCancellationRequested
                               && next < input.Length then
                                let index = next
                                next <- next + 1
                                running <- running + 1
                                try
                                    let work = check input[index]
                                    let runner = async {
                                        let! caught = Async.Catch work
                                        match caught with
                                        | Choice1Of2 result ->
                                            match result with
                                            | Ok _ -> ()
                                            | Error error -> claimOutcome (Choice1Of3 error)
                                            inbox.Post(Completed(index, result))
                                        | Choice2Of2 ex ->
                                            claimOutcome (Choice2Of3 ex)
                                            inbox.Post(Faulted(index, ex))
                                    }
                                    let cancelled ex =
                                        lock gate (fun () ->
                                            stopRequested <- true
                                            if outcome.IsNone
                                               && not cts.IsCancellationRequested
                                               && not parentToken.IsCancellationRequested then
                                                outcome <- Some (Choice3Of3 ex))
                                        inbox.Post(Cancelled(index, ex))
                                    Async.StartImmediate(
                                        Async.TryCancelled(runner, cancelled),
                                        cancellationToken = cts.Token)
                                with ex ->
                                    stopRequested <- true
                                    if outcome.IsNone then
                                        outcome <- Some (Choice2Of3 ex)
                                    synchronousError <- Some(index, ex))
                        match synchronousError with
                        | Some (index, ex) -> inbox.Post(Faulted(index, ex))
                        | None -> ()

                    let rec loop () = async {
                        let! event = inbox.Receive()
                        match event with
                        | Completed (index, result) ->
                            running <- running - 1
                            match result with
                            | Ok value ->
                                let mayContinue =
                                    lock gate (fun () ->
                                        not stopRequested
                                        && not cts.IsCancellationRequested
                                        && not parentToken.IsCancellationRequested)
                                if mayContinue then
                                    results[index] <- value
                                    if next < input.Length then
                                        startNext ()
                            | Error _ ->
                                if not cts.IsCancellationRequested then
                                    cts.Cancel()
                        | Faulted _ ->
                            running <- running - 1
                            if not cts.IsCancellationRequested then
                                cts.Cancel()
                        | Cancelled _ ->
                            running <- running - 1
                            if not cts.IsCancellationRequested then
                                cts.Cancel()
                        | ExternalCancellation ->
                            markStopped ()
                            if not cts.IsCancellationRequested then
                                cts.Cancel()

                        if running = 0 && (isStopped () || next = input.Length) then
                            finish ()
                            return ()
                        else
                            return! loop()
                    }

                    if input.Length = 0 then
                        finish ()
                        return ()
                    else
                        for _ = 1 to min limit input.Length do
                            startNext ()
                        if running = 0 then
                            finish ()
                            return ()
                        else
                            return! loop()
                })

            registration <- parentToken.Register(fun () -> worker.Post(ExternalCancellation))
            worker.Start()
            if parentToken.IsCancellationRequested then
                worker.Post(ExternalCancellation))
    }
