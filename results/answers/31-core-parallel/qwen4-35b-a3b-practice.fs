module Solution

open System
open System.Threading

type private Outcome<'b, 'e> =
    | Value of Result<'b, 'e>
    | Exception of exn
    | Cancelled

/// Runs `check` over `items` with at most `limit` checks running at the same time.
/// Checks are started in the order of the list. The first Error stops further
/// checks and cancels the running ones through their cancellation token.
let traverseParallel (limit: int) (check: 'a -> Async<Result<'b, 'e>>) (items: 'a list) : Async<Result<'b list, 'e>> =
    async {
        match items with
        | [] -> return Ok []
        | _ ->
            let limit = max 1 limit
            let itemsArr = List.toArray items
            use cts = new CancellationTokenSource()
            let! outerToken = Async.CancellationToken
            use outerReg = outerToken.Register(fun () -> cts.Cancel())
            let results = Array.zeroCreate<'b option> itemsArr.Length
            let firstError = ref None
            let nextIndex = ref 0

            let setError (e: 'e) =
                lock firstError (fun () ->
                    if Option.isNone !firstError then
                        firstError := Some e)

            // Run a single check so that its cancellation token is the run's token:
            // cancelling `cts` cancels the running check through its token.
            let runCheck (item: 'a) =
                Async.FromContinuations (fun (sc, ec, cc) ->
                    try
                        Async.StartWithContinuations(check item, sc, ec, cc, cts.Token)
                    with ex ->
                        ec ex)

            let rec worker () =
                async {
                    if not cts.Token.IsCancellationRequested then
                        let i = Interlocked.Increment(nextIndex) - 1
                        if i < itemsArr.Length && not cts.Token.IsCancellationRequested then
                            let! outcome =
                                async {
                                    try
                                        let! r = runCheck itemsArr.[i]
                                        return Value r
                                    with
                                    | :? OperationCanceledException -> return Cancelled
                                    | ex ->
                                        cts.Cancel()
                                        return Exception ex
                                }
                            match outcome with
                            | Value (Ok v) -> results.[i] <- Some v
                            | Value (Error e) ->
                                setError e
                                cts.Cancel()
                            | Exception ex -> raise ex
                            | Cancelled -> ()
                            return! worker ()
                }

            let! _ =
                [ 0 .. min limit itemsArr.Length - 1 ]
                |> List.map (fun _ -> worker ())
                |> Async.Parallel

            outerToken.ThrowIfCancellationRequested()

            match !firstError with
            | Some e -> return Error e
            | None -> return Ok (results |> Array.toList |> List.map Option.get)
    }
