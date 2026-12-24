module Solution

open System
open System.Threading
open System.Threading.Tasks

type private CheckOutcome<'b, 'e> =
    | CheckReturned of Result<'b, 'e>
    | CheckThrew of exn
    | CheckWasCancelled of OperationCanceledException

type private TraverseFailure<'e> =
    | FirstError of 'e
    | FirstException of exn
    | ExternalCancellation of OperationCanceledException

type private ParentOutcome<'b, 'e> =
    | ParentSuccess of Result<'b list, 'e>
    | ParentException of exn
    | ParentCancellation of OperationCanceledException

let traverseParallel (limit: int) (check: 'a -> Async<Result<'b, 'e>>) (items: 'a list) : Async<Result<'b list, 'e>> =
    async {
        let! outerCt = Async.CancellationToken
        return!
            Async.FromContinuations(fun (successCont, exceptionCont, cancellationCont) ->
                if outerCt.IsCancellationRequested then
                    cancellationCont (OperationCanceledException(outerCt))
                else
                    let array = List.toArray items
                    let count = array.Length
                    if count = 0 then
                        successCont (Ok [])
                    else
                        let maxConcurrent = min limit count
                        let results = Array.zeroCreate<'b> count
                        let cts = new CancellationTokenSource()
                        let gate = obj ()
                        let mutable nextIndex = 0
                        let mutable finalFailure: TraverseFailure<'e> option = None
                        let mutable parentFinished = false
                        let mutable cancelDepth = 0
                        let mutable ctsDisposeRequested = false
                        let mutable ctsDisposed = false
                        let mutable outerRegistrationAssigned = false
                        let mutable outerRegistration = Unchecked.defaultof<CancellationTokenRegistration>

                        let setFailureLocked failure =
                            if parentFinished || finalFailure.IsSome then
                                false
                            else
                                finalFailure <- Some failure
                                true

                        let disposeCtsNow () =
                            let shouldDispose =
                                lock gate (fun () ->
                                    if not ctsDisposed && cancelDepth = 0 && ctsDisposeRequested then
                                        ctsDisposed <- true
                                        true
                                    else
                                        false)
                            if shouldDispose then
                                try cts.Dispose() with _ -> ()

                        let requestCtsDispose () =
                            lock gate (fun () -> ctsDisposeRequested <- true)
                            disposeCtsNow ()

                        let cancelChecks () =
                            let shouldCancel =
                                lock gate (fun () ->
                                    if ctsDisposed || cts.IsCancellationRequested then
                                        false
                                    else
                                        cancelDepth <- cancelDepth + 1
                                        true)
                            if shouldCancel then
                                try
                                    try cts.Cancel() with _ -> ()
                                finally
                                    lock gate (fun () -> cancelDepth <- cancelDepth - 1)
                                    disposeCtsNow ()

                        let setFailure failure =
                            let shouldCancel = lock gate (fun () -> setFailureLocked failure)
                            if shouldCancel then cancelChecks ()

                        let disposeOuterRegistration () =
                            let registration =
                                lock gate (fun () ->
                                    if outerRegistrationAssigned then
                                        let registration = outerRegistration
                                        outerRegistrationAssigned <- false
                                        Some registration
                                    else
                                        None)
                            match registration with
                            | Some registration ->
                                try registration.Dispose() with _ -> ()
                            | None -> ()

                        let completeParent () =
                            let action =
                                lock gate (fun () ->
                                    if parentFinished then
                                        None
                                    else
                                        parentFinished <- true
                                        ctsDisposeRequested <- true
                                        let action =
                                            match finalFailure with
                                            | Some (FirstError error) -> ParentSuccess(Error error)
                                            | Some (FirstException ex) -> ParentException ex
                                            | Some (ExternalCancellation oce) -> ParentCancellation oce
                                            | None -> ParentSuccess(Ok(List.ofArray results))
                                        Some action)
                            match action with
                            | None -> ()
                            | Some action ->
                                disposeOuterRegistration ()
                                disposeCtsNow ()
                                match action with
                                | ParentSuccess result -> successCont result
                                | ParentException ex -> exceptionCont ex
                                | ParentCancellation oce -> cancellationCont oce

                        if outerCt.CanBeCanceled then
                            let registration =
                                outerCt.Register(fun () ->
                                    setFailure (ExternalCancellation(OperationCanceledException(outerCt))))
                            lock gate (fun () ->
                                outerRegistration <- registration
                                outerRegistrationAssigned <- true)
                            if lock gate (fun () -> parentFinished) then
                                disposeOuterRegistration ()

                        MailboxProcessor.Start(
                            (fun inbox ->
                                let handleCompletion index outcome =
                                    let shouldCancel =
                                        lock gate (fun () ->
                                            match outcome with
                                            | CheckReturned(Ok value) ->
                                                if finalFailure.IsNone then
                                                    results[index] <- value
                                                false
                                            | CheckReturned(Error error) ->
                                                setFailureLocked (FirstError error)
                                            | CheckThrew ex ->
                                                let expectedCancellation =
                                                    cts.IsCancellationRequested && (ex :? OperationCanceledException)
                                                if expectedCancellation then false
                                                else setFailureLocked (FirstException ex)
                                            | CheckWasCancelled oce ->
                                                if cts.IsCancellationRequested then false
                                                else setFailureLocked (FirstException(oce :> exn)))
                                    if shouldCancel then cancelChecks ()
                                    try inbox.Post(()) with _ -> ()

                                let startCheck index =
                                    let checkGate = obj ()
                                    let mutable completionReported = false
                                    let reportOnce outcome =
                                        let shouldReport =
                                            lock checkGate (fun () ->
                                                if completionReported then
                                                    false
                                                else
                                                    completionReported <- true
                                                    true)
                                        if shouldReport then
                                            handleCompletion index outcome

                                    let inner =
                                        async {
                                            try
                                                let! result = check array[index]
                                                reportOnce (CheckReturned result)
                                            with ex ->
                                                reportOnce (CheckThrew ex)
                                        }

                                    let onCompleted (task: Task<unit>) =
                                        let outcome =
                                            lock checkGate (fun () ->
                                                if completionReported then
                                                    None
                                                elif task.IsCanceled then
                                                    Some(CheckWasCancelled(OperationCanceledException(cts.Token)))
                                                elif task.IsFaulted && not (isNull task.Exception) then
                                                    Some(CheckThrew(task.Exception.GetBaseException()))
                                                else
                                                    Some(CheckWasCancelled(OperationCanceledException(cts.Token))))
                                        match outcome with
                                        | Some outcome -> reportOnce outcome
                                        | None -> ()

                                    try
                                        let task = Async.StartImmediateAsTask(inner, cancellationToken = cts.Token)
                                        if task.IsCompleted then
                                            onCompleted task
                                        else
                                            task.ContinueWith((fun (finishedTask: Task<unit>) -> onCompleted finishedTask), TaskContinuationOptions.ExecuteSynchronously)
                                            |> ignore
                                    with ex ->
                                        reportOnce (CheckThrew ex)

                                let rec waitForCompletion running =
                                    async {
                                        let! _ = inbox.Receive()
                                        return! coordinator (running - 1)
                                    }

                                and coordinator running =
                                    async {
                                        let mutable running = running
                                        let mutable launching = true
                                        while launching && running < maxConcurrent do
                                            let next =
                                                lock gate (fun () ->
                                                    if parentFinished
                                                       || finalFailure.IsSome
                                                       || cts.IsCancellationRequested
                                                       || nextIndex >= count then
                                                        None
                                                    else
                                                        let index = nextIndex
                                                        nextIndex <- nextIndex + 1
                                                        Some index)
                                            match next with
                                            | None -> launching <- false
                                            | Some index ->
                                                running <- running + 1
                                                startCheck index
                                        if running = 0 then
                                            completeParent ()
                                        else
                                            return! waitForCompletion running
                                    }

                                coordinator 0),
                            cancellationToken = CancellationToken.None)
                        |> ignore)
    }
