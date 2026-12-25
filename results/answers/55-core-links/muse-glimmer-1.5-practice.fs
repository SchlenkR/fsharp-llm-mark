module Solution

open System
open System.Threading
open System.Threading.Tasks

type private Failure<'e> =
    | Err of 'e
    | Exc of exn

let private joinAll (task: Task<unit array>) : Async<unit> =
    Async.FromContinuations(fun (success, error, _cancel) ->
        task.ContinueWith(
            fun (t: Task<unit array>) ->
                if t.IsFaulted then
                    match t.Exception with
                    | null -> error (Exception("Task faulted"))
                    | agg ->
                        if agg.InnerException <> null then
                            error agg.InnerException
                        else
                            error agg
                elif t.IsCanceled then
                    error (OperationCanceledException())
                else
                    success ()
        )
        |> ignore)

let traverseParallel (limit: int) (check: 'a -> Async<Result<'b, 'e>>) (items: 'a list) : Async<Result<'b list, 'e>> =
    async {
        let! outerToken = Async.CancellationToken
        if items.IsEmpty then
            if outerToken.IsCancellationRequested then
                return raise (OperationCanceledException())
            else
                return Ok []
        else
            use cts = CancellationTokenSource.CreateLinkedTokenSource(outerToken)
            let gate = obj ()
            let mutable remaining = items
            let mutable nextIndex = 0
            let mutable failure: Failure<'e> option = None
            let results: 'b option array = Array.create items.Length None

            let tryRecord (f: Failure<'e>) : bool =
                lock gate (fun () ->
                    if failure.IsNone then
                        failure <- Some f
                        true
                    else
                        false)

            let worker () =
                async {
                    let mutable doneFlag = false
                    while not doneFlag do
                        let taken =
                            lock gate (fun () ->
                                if failure.IsSome || cts.IsCancellationRequested then
                                    None
                                else
                                    match remaining with
                                    | [] -> None
                                    | x :: xs ->
                                        remaining <- xs
                                        let idx = nextIndex
                                        nextIndex <- nextIndex + 1
                                        Some (idx, x))
                        match taken with
                        | None ->
                            doneFlag <- true
                        | Some (idx, item) ->
                            let shouldRun =
                                lock gate (fun () -> failure.IsNone && not cts.IsCancellationRequested)
                            if not shouldRun then
                                doneFlag <- true
                            else
                                try
                                    let! res = check item
                                    match res with
                                    | Ok v ->
                                        lock gate (fun () -> results.[idx] <- Some v)
                                    | Error e ->
                                        if tryRecord (Err e) then
                                            cts.Cancel()
                                        doneFlag <- true
                                with
                                | :? OperationCanceledException as oce ->
                                    if not cts.IsCancellationRequested then
                                        if tryRecord (Exc oce) then
                                            cts.Cancel()
                                    doneFlag <- true
                                | ex ->
                                    if tryRecord (Exc ex) then
                                        cts.Cancel()
                                    doneFlag <- true
                }

            let workerCount = min limit items.Length
            let tasks =
                [ for _ in 1 .. workerCount ->
                    Async.StartAsTask(worker(), cancellationToken = cts.Token) ]

            let mutable awaitError: exn option = None
            try
                let! _ = joinAll (Task.WhenAll(tasks))
                ()
            with
            | :? OperationCanceledException as oce ->
                awaitError <- Some oce
            | ex ->
                awaitError <- Some ex

            match failure with
            | Some (Err e) ->
                return Error e
            | Some (Exc ex) ->
                return raise ex
            | None ->
                if outerToken.IsCancellationRequested then
                    match awaitError with
                    | Some (:? OperationCanceledException as oce) ->
                        return raise oce
                    | _ ->
                        return raise (OperationCanceledException())
                else
                    match awaitError with
                    | Some ex ->
                        return raise ex
                    | None ->
                        let values =
                            results
                            |> Array.toList
                            |> List.map (fun o ->
                                match o with
                                | Some v -> v
                                | None -> failwith "traverseParallel: missing result")
                        return Ok values
    }
