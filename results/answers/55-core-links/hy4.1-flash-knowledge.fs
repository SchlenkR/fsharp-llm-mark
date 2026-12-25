module Solution

open System
open System.Collections.Generic
open System.Threading
open System.Threading.Tasks
open Microsoft.FSharp.Control

type private Terminal<'b, 'e> =
    | FailedWithError of 'e
    | FailedWithException of exn
    | CanceledExternally

type private ItemOutcome<'b, 'e> =
    | ItemOk of int * 'b
    | ItemError of int * 'e
    | ItemException of int * exn
    | ItemCanceled of int

let traverseParallel (limit: int) (check: 'a -> Async<Result<'b, 'e>>) (items: 'a list) : Async<Result<'b list, 'e>> =
    async {
        let! outerToken = Async.CancellationToken
        if outerToken.IsCancellationRequested then
            return! Async.FromContinuations(fun (_, _, ccont) -> ccont (OperationCanceledException(outerToken)))
        if limit < 1 then
            invalidArg "limit" "The limit must be at least 1."

        return! Async.FromContinuations(fun (cont, econt, ccont) ->
            let pending = Queue<int * 'a>()
            let mutable count = 0
            for item in items do
                pending.Enqueue((count, item))
                count <- count + 1

            let results : 'b option array = Array.create count None
            let active = ResizeArray<Task<ItemOutcome<'b, 'e>>>()
            let innerCts = new CancellationTokenSource()
            let failureSignal = TaskCompletionSource<unit>(TaskCreationOptions.RunContinuationsAsynchronously)
            let stateLock = obj()
            let terminalRef : Terminal<'b, 'e> option ref = ref None
            let outerRegistrationRef : CancellationTokenRegistration ref =
                ref (Unchecked.defaultof<CancellationTokenRegistration>)
            let registrationDisposed = ref false

            let cancelInner () =
                try
                    innerCts.Cancel()
                with _ -> ()

            let getTerminal () =
                lock stateLock (fun () -> !terminalRef)

            let trySetTerminal (candidate: Terminal<'b, 'e>) : bool =
                let won =
                    lock stateLock (fun () ->
                        match !terminalRef with
                        | Some _ -> false
                        | None ->
                            let effective =
                                match candidate with
                                | CanceledExternally -> CanceledExternally
                                | _ when outerToken.IsCancellationRequested -> CanceledExternally
                                | _ -> candidate
                            terminalRef := Some effective
                            true)
                if won then
                    cancelInner()
                    failureSignal.TrySetResult(()) |> ignore
                won

            let ensureOuterCanceled () =
                if outerToken.IsCancellationRequested then
                    trySetTerminal CanceledExternally |> ignore

            let disposeOuterRegistration () =
                if not (!registrationDisposed) then
                    registrationDisposed := true
                    try outerRegistrationRef.Value.Unregister() |> ignore with _ -> ()

            let deliverTerminal (terminalValue: Terminal<'b, 'e>) =
                match terminalValue with
                | FailedWithError e -> cont (Error e)
                | FailedWithException ex -> econt ex
                | CanceledExternally -> ccont (OperationCanceledException(outerToken))

            let startOne (index: int) (item: 'a) : Task<ItemOutcome<'b, 'e>> =
                let completion =
                    TaskCompletionSource<ItemOutcome<'b, 'e>>(TaskCreationOptions.RunContinuationsAsynchronously)

                let setOutcome (outcome: ItemOutcome<'b, 'e>) =
                    completion.TrySetResult(outcome) |> ignore

                ensureOuterCanceled()

                let delayed : Async<Result<'b, 'e>> =
                    async.Delay(fun () ->
                        try
                            check item
                        with ex ->
                            Async.FromContinuations(fun (_, econt', _) -> econt' ex))

                if Option.isSome (getTerminal()) || innerCts.IsCancellationRequested then
                    setOutcome (ItemCanceled index)
                else
                    Async.StartWithContinuations(
                        delayed,
                        (fun result ->
                            match result with
                            | Ok value ->
                                if innerCts.IsCancellationRequested then
                                    setOutcome (ItemCanceled index)
                                else
                                    setOutcome (ItemOk(index, value))
                            | Error err ->
                                let won = trySetTerminal (FailedWithError err)
                                if won then setOutcome (ItemError(index, err))
                                else setOutcome (ItemCanceled index)),
                        (fun ex ->
                            let won = trySetTerminal (FailedWithException ex)
                            if won then setOutcome (ItemException(index, ex))
                            else setOutcome (ItemCanceled index)),
                        (fun oce ->
                            let won =
                                if innerCts.IsCancellationRequested then false
                                else trySetTerminal (FailedWithException (oce :> exn))
                            if won then setOutcome (ItemException(index, oce :> exn))
                            else setOutcome (ItemCanceled index)),
                        cancellationToken = innerCts.Token)
                completion.Task

            let buildResults () : 'b list =
                let rec loop i acc =
                    if i < 0 then acc
                    else
                        match results.[i] with
                        | Some value -> loop (i - 1) (value :: acc)
                        | None -> raise (InvalidOperationException("A check completed without a result."))
                loop (results.Length - 1) []

            let finishTerminal (terminalValue: Terminal<'b, 'e>) : Async<Result<'b list, 'e>> =
                async {
                    if not (failureSignal.Task.IsCompleted) then
                        let! _awaited = Async.AwaitTask failureSignal.Task
                        ()
                    match terminalValue with
                    | FailedWithError e -> return Error e
                    | FailedWithException ex -> return! Async.FromContinuations(fun (_, econt', _) -> econt' ex)
                    | CanceledExternally ->
                        return! Async.FromContinuations(fun (_, _, ccont') -> ccont' (OperationCanceledException(outerToken)))
                }

            let rec scheduler () : Async<Result<'b list, 'e>> =
                async {
                    ensureOuterCanceled()
                    match getTerminal() with
                    | Some terminalValue -> return! finishTerminal terminalValue
                    | None ->
                        while active.Count < limit && pending.Count > 0 && Option.isNone (getTerminal()) && not (failureSignal.Task.IsCompleted) && not (outerToken.IsCancellationRequested) do
                            let (index, item) = pending.Dequeue()
                            active.Add(startOne index item)

                        if active.Count = 0 then
                            ensureOuterCanceled()
                            match getTerminal() with
                            | Some terminalValue -> return! finishTerminal terminalValue
                            | None -> return Ok (buildResults())
                        else
                            let waitTasks : Task[] = Array.zeroCreate (active.Count + 1)
                            for i in 0 .. (active.Count - 1) do
                                waitTasks.[i] <- active.[i] :> Task
                            waitTasks.[active.Count] <- failureSignal.Task :> Task

                            let! _completed = Async.AwaitTask(Task.WhenAny(waitTasks))
                            ensureOuterCanceled()
                            match getTerminal() with
                            | Some terminalValue -> return! finishTerminal terminalValue
                            | None ->
                                for i = (active.Count - 1) downto 0 do
                                    if Option.isNone (getTerminal()) then
                                        let task = active.[i]
                                        if task.IsCompleted then
                                            active.RemoveAt(i)
                                            let! outcome = Async.AwaitTask task
                                            match outcome with
                                            | ItemOk(index, value) -> results.[index] <- Some value
                                            | ItemError(_, err) -> trySetTerminal (FailedWithError err) |> ignore
                                            | ItemException(_, ex) -> trySetTerminal (FailedWithException ex) |> ignore
                                            | ItemCanceled _ ->
                                                if not innerCts.IsCancellationRequested then
                                                    trySetTerminal (FailedWithException (OperationCanceledException())) |> ignore
                                return! scheduler()
                }

            let registered =
                try
                    Choice1Of2 (outerToken.Register(Action(fun () -> trySetTerminal CanceledExternally |> ignore), false))
                with ex ->
                    Choice2Of2 ex

            match registered with
            | Choice2Of2 ex ->
                innerCts.Dispose()
                econt ex
            | Choice1Of2 registration ->
                outerRegistrationRef.Value <- registration
                Async.StartWithContinuations(
                    scheduler(),
                    (fun result ->
                        ensureOuterCanceled()
                        match getTerminal() with
                        | Some terminalValue ->
                            disposeOuterRegistration()
                            deliverTerminal terminalValue
                        | None ->
                            disposeOuterRegistration()
                            ensureOuterCanceled()
                            match getTerminal() with
                            | Some terminalValue -> deliverTerminal terminalValue
                            | None ->
                                if outerToken.IsCancellationRequested then
                                    ensureOuterCanceled()
                                    ccont (OperationCanceledException(outerToken))
                                else
                                    match result with
                                    | Ok values ->
                                        innerCts.Dispose()
                                        cont (Ok values)
                                    | Error e -> cont (Error e)),
                    (fun ex ->
                        ensureOuterCanceled()
                        disposeOuterRegistration()
                        ensureOuterCanceled()
                        match getTerminal() with
                        | Some CanceledExternally -> ccont (OperationCanceledException(outerToken))
                        | Some (FailedWithError e) -> cont (Error e)
                        | Some (FailedWithException checkEx) -> econt checkEx
                        | None ->
                            cancelInner()
                            econt ex),
                    (fun _ ->
                        ensureOuterCanceled()
                        disposeOuterRegistration()
                        ensureOuterCanceled()
                        match getTerminal() with
                        | Some (FailedWithError e) -> cont (Error e)
                        | Some (FailedWithException ex) -> econt ex
                        | _ ->
                            cancelInner()
                            ccont (OperationCanceledException(outerToken))),
                    cancellationToken = CancellationToken.None)
        )
    }
