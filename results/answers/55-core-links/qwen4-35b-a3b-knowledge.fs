module Solution

open System
open System.Threading
open System.Threading.Tasks

// Runs `check` over `items` with at most `limit` checks in flight.
// Items are consumed from the front of the list; results keep list order.
// The first Error (or first exception) wins: no further checks are started and
// the checks already running are cancelled through their cancellation token.
let traverseParallel (limit: int) (check: 'a -> Async<Result<'b, 'e>>) (items: 'a list) : Async<Result<'b list, 'e>> =
    async {
        let! outerToken = Async.CancellationToken
        let items = Array.ofList items
        let n = items.Length
        if n = 0 then
            return Ok []
        else
            use cts = CancellationTokenSource.CreateLinkedTokenSource(outerToken)
            let token = cts.Token
            let limit = max 1 limit
            return! Async.FromContinuations (fun (cont, econt, ccont) ->
                let results = Array.init n (fun _ -> Unchecked.defaultof<'b>)
                let sync = obj ()
                let mutable nextIndex = 0
                let mutable running = 0
                let mutable error: 'e option = None
                let mutable failure: exn option = None
                let mutable completed = false

                let complete () =
                    if not completed then
                        if outerToken.IsCancellationRequested then
                            completed <- true
                            ccont ()
                        elif error.IsSome then
                            completed <- true
                            cont (Error error.Value)
                        elif failure.IsSome then
                            completed <- true
                            econt failure.Value
                        elif running = 0 && nextIndex >= n then
                            completed <- true
                            cont (Ok (Array.toList results))

                let rec pump () =
                    while not completed
                          && not token.IsCancellationRequested
                          && error.IsNone
                          && failure.IsNone
                          && nextIndex < n
                          && running < limit do
                        let i = nextIndex
                        nextIndex <- nextIndex + 1
                        running <- running + 1
                        let task = Async.StartAsTask(check items.[i], cancellationToken = token)
                        Async.StartWithContinuations(
                            Async.AwaitTask task,
                            (fun r ->
                                lock sync (fun () ->
                                    running <- running - 1
                                    match r with
                                    | Ok b -> results.[i] <- b
                                    | Error e ->
                                        if not completed && error.IsNone && failure.IsNone then
                                            error <- Some e
                                            cts.Cancel ()
                                    pump ()
                                    complete ()),
                            (fun e ->
                                lock sync (fun () ->
                                    running <- running - 1
                                    let e =
                                        match e with
                                        | :? AggregateException as ae when ae.InnerExceptions.Count = 1 -> ae.InnerExceptions.[0]
                                        | _ -> e
                                    if not completed && error.IsNone && failure.IsNone
                                       && not (e :? OperationCanceledException && token.IsCancellationRequested) then
                                        failure <- Some e
                                        cts.Cancel ()
                                    pump ()
                                    complete ()),
                            (fun () ->
                                lock sync (fun () ->
                                    running <- running - 1
                                    pump ()
                                    complete ())))

                lock sync (fun () ->
                    pump ()
                    complete ())
            )
    }
