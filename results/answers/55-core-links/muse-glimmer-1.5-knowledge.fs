module Solution

open System
open System.Collections.Generic
open System.Threading
open System.Threading.Tasks

type private Completion<'e> =
    | SuccessCompletion of int
    | FailureCompletion of 'e
    | ExceptionCompletion of exn
    | CancelledCompletion

type private Terminal<'e> =
    | ErrorTerminal of 'e
    | ExceptionTerminal of exn

let traverseParallel (limit: int) (check: 'a -> Async<Result<'b, 'e>>) (items: 'a list) : Async<Result<'b list, 'e>> =
    async {
        if List.isEmpty items then
            return Ok []
        let itemsArray = Array.ofList items
        let n = itemsArray.Length
        let! outerCt = Async.CancellationToken
        use cts = CancellationTokenSource.CreateLinkedTokenSource(outerCt)
        let lockObj = obj()
        let pending = Queue<Completion<'e>>()
        let results = Array.create n Unchecked.defaultof<'b>
        let mutable firstTerminal : Terminal<'e> option = None
        let mutable waiter : TaskCompletionSource<unit> option = None
        let mutable nextIndex = 0
        let mutable runningCount = 0
        let mutable outerCancelled = false

        let takeWaiter () =
            match waiter with
            | Some w ->
                waiter <- None
                Some w
            | None -> None

        let signalWaiter (wOpt: TaskCompletionSource<unit> option) =
            match wOpt with
            | Some w -> w.TrySetResult(()) |> ignore
            | None -> ()

        let makeWrapper (idx: int) (item: 'a) : Async<unit> =
            async {
                try
                    let! result = check item
                    let isFirst, wOpt =
                        lock lockObj (fun () ->
                            match result with
                            | Ok v ->
                                results.[idx] <- v
                                pending.Enqueue(SuccessCompletion idx)
                                (false, takeWaiter())
                            | Error e ->
                                let isFirst = firstTerminal.IsNone
                                if isFirst then
                                    firstTerminal <- Some (ErrorTerminal e)
                                pending.Enqueue(FailureCompletion e)
                                (isFirst, takeWaiter()))
                    if isFirst then
                        try
                            cts.Cancel()
                        with _ ->
                            ()
                    signalWaiter wOpt
                with
                | :? OperationCanceledException ->
                    let wOpt =
                        lock lockObj (fun () ->
                            pending.Enqueue(CancelledCompletion)
                            takeWaiter())
                    signalWaiter wOpt
                | ex ->
                    let isFirst, wOpt =
                        lock lockObj (fun () ->
                            let isFirst = firstTerminal.IsNone
                            if isFirst then
                                firstTerminal <- Some (ExceptionTerminal ex)
                            pending.Enqueue(ExceptionCompletion ex)
                            (isFirst, takeWaiter()))
                    if isFirst then
                        try
                            cts.Cancel()
                        with _ ->
                            ()
                    signalWaiter wOpt
            }

        let rec waitForCompletion () : Async<Completion<'e>> =
            async {
                let pendingOpt =
                    lock lockObj (fun () ->
                        if pending.Count > 0 then
                            Some (pending.Dequeue())
                        else
                            None)
                match pendingOpt with
                | Some c -> return c
                | None ->
                    let tcs = TaskCompletionSource<unit>(TaskCreationOptions.RunContinuationsAsynchronously)
                    let registered =
                        lock lockObj (fun () ->
                            if pending.Count > 0 then
                                false
                            else
                                waiter <- Some tcs
                                true)
                    if not registered then
                        return! waitForCompletion()
                    else
                        do! Async.AwaitTask(tcs.Task, cancellationToken = CancellationToken.None)
                        let nextOpt =
                            lock lockObj (fun () ->
                                waiter <- None
                                if pending.Count > 0 then
                                    Some (pending.Dequeue())
                                else
                                    None)
                        match nextOpt with
                        | Some c -> return c
                        | None -> return! waitForCompletion()
            }

        let rec launchBatch () : Async<unit> =
            async {
                let hasTerminal =
                    lock lockObj (fun () -> firstTerminal.IsSome)
                if not hasTerminal && not outerCancelled && not outerCt.IsCancellationRequested && runningCount < limit && nextIndex < n then
                    let idx = nextIndex
                    nextIndex <- idx + 1
                    runningCount <- runningCount + 1
                    let! _ = Async.StartChild(makeWrapper idx itemsArray.[idx], cancellationToken = cts.Token)
                    return! launchBatch()
                else
                    return ()
            }

        let rec loop () : Async<Result<'b list, 'e>> =
            async {
                if runningCount = 0 then
                    let terminal =
                        lock lockObj (fun () -> firstTerminal)
                    match terminal with
                    | Some (ErrorTerminal e) -> return Error e
                    | Some (ExceptionTerminal ex) -> raise ex
                    | None ->
                        if outerCancelled then
                            raise (AsyncCancelledException())
                        else
                            return Ok (Array.toList results)
                else
                    let! completion = waitForCompletion()
                    runningCount <- runningCount - 1
                    match completion with
                    | SuccessCompletion _ ->
                        do! launchBatch()
                        return! loop()
                    | FailureCompletion _ | ExceptionCompletion _ ->
                        return! loop()
                    | CancelledCompletion ->
                        let hasTerminal =
                            lock lockObj (fun () -> firstTerminal.IsSome)
                        if not hasTerminal then
                            outerCancelled <- true
                        return! loop()
            }

        do! launchBatch()
        return! loop()
    }
