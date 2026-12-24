module Solution

open System
open System.Collections.Generic
open System.Threading
open System.Threading.Tasks

type private CheckCompletion<'b, 'e> =
    | CheckSucceeded of int * 'b
    | CheckFailed of 'e
    | CheckException of exn
    | CheckCancelled

let traverseParallel
    (limit: int)
    (check: 'a -> Async<Result<'b, 'e>>)
    (items: 'a list)
    : Async<Result<'b list, 'e>> =
    async {
        if limit < 1 then
            invalidArg "limit" "The limit must be at least 1."

        let itemArray = List.toArray items
        let count = itemArray.Length
        let values = Array.zeroCreate<'b> count
        let completionSource =
            TaskCompletionSource<Result<'b list, 'e>>(
                TaskCreationOptions.RunContinuationsAsynchronously)
        let completions = Queue<CheckCompletion<'b, 'e>>()
        let gate = obj()
        let mutable nextIndex = 0
        let mutable active = 0
        let mutable finished = 0
        let mutable failed = false
        let mutable draining = false

        let outerToken = Async.CancellationToken
        use linked =
            CancellationTokenSource.CreateLinkedTokenSource([| outerToken |])
        let token = linked.Token
        use outerRegistration =
            outerToken.Register(Action(fun () ->
                completionSource.TrySetCanceled(outerToken) |> ignore))

        let rec enqueue completion =
            let mutable shouldDrain = false
            lock gate (fun () ->
                completions.Enqueue(completion)
                if not draining then
                    draining <- true
                    shouldDrain <- true)
            if shouldDrain then
                drain()

        and drain () =
            let mutable running = true
            while running do
                let mutable nextCompletion = None
                let mutable shouldStart = false
                let mutable shouldStop = false
                lock gate (fun () ->
                    if failed || token.IsCancellationRequested then
                        completions.Clear()
                        draining <- false
                        shouldStop <- true
                    elif completions.Count > 0 then
                        nextCompletion <- Some(completions.Dequeue())
                    elif active < limit && nextIndex < count then
                        shouldStart <- true
                    else
                        draining <- false
                        shouldStop <- true)

                if shouldStop then
                    running <- false
                elif nextCompletion.IsSome then
                    process nextCompletion.Value
                elif shouldStart then
                    startOne()

        and startOne () =
            let index = nextIndex
            let item = itemArray.[index]
            nextIndex <- index + 1
            active <- active + 1
            let computation = async { return! check item }
            try
                Async.StartWithContinuations(
                    computation,
                    (fun result ->
                        match result with
                        | Ok value -> enqueue(CheckSucceeded(index, value))
                        | Error error -> enqueue(CheckFailed error)),
                    (fun ex -> enqueue(CheckException ex)),
                    (fun () -> enqueue CheckCancelled),
                    cancellationToken = token)
            with ex ->
                enqueue(CheckException ex)

        and process completion =
            match completion with
            | CheckSucceeded(index, value) ->
                if not failed && not token.IsCancellationRequested then
                    values.[index] <- value
                    active <- active - 1
                    finished <- finished + 1
                    if finished = count then
                        completionSource.TrySetResult(Ok(List.ofArray values)) |> ignore
            | CheckFailed error ->
                fail (fun () ->
                    completionSource.TrySetResult(Error error) |> ignore)
            | CheckException ex ->
                fail (fun () ->
                    completionSource.TrySetException(ex) |> ignore)
            | CheckCancelled ->
                fail (fun () ->
                    completionSource.TrySetCanceled() |> ignore)

        and fail setOutcome =
            let shouldFail =
                lock gate (fun () ->
                    if failed || token.IsCancellationRequested then
                        false
                    else
                        failed <- true
                        true)
            if shouldFail then
                try
                    linked.Cancel()
                with _ ->
                    ()
                setOutcome()

        if count = 0 then
            completionSource.TrySetResult(Ok []) |> ignore
        else
            lock gate (fun () -> draining <- true)
            drain()

        return! Async.AwaitTask(completionSource.Task)
    }
