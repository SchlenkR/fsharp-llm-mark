module Solution

open System
open System.Collections.Generic
open System.Threading

/// Runs `check` over every element of `items`, allowing at most `limit` checks to run at
/// the same time.
///
/// * checks are started in the order of the list and their values are returned in that
///   same order;
/// * the first error ends the traversal: no further check is started and the checks that
///   are already running are cancelled through their cancellation token;
/// * an exception raised by a check is passed on to the caller;
/// * cancelling the returned computation cancels every running check.
///
/// Nothing is started before the returned computation is started and every start runs all
/// checks again. No thread is ever blocked.
let traverseParallel (limit: int) (check: 'a -> Async<Result<'b, 'e>>) (items: 'a list) : Async<Result<'b list, 'e>> =
    async {
        let items = Array.ofList items
        let total = Array.length items
        let limit = max 1 limit

        if total = 0 then
            return Ok []

        else
            let! token = Async.CancellationToken

            let gate = obj ()
            let results = Array.zeroCreate<'b option> total
            let pending = Queue<int>(total)

            for index in total - 1 .. -1 .. 0 do
                pending.Enqueue index

            let actives = List<CancellationTokenSource>()
            let mutable running = 0
            let mutable stopped = false
            let mutable failure: 'e option = None
            let mutable crash: exn option = None

            let mutable callbacks: ((Result<'b list, 'e> -> unit) * (exn -> unit) * (OperationCanceledException -> unit)) option = None

            let mutable pumping = false

            let detach () =
                let sources = actives.ToArray()
                actives.Clear ()
                sources

            let rec finish () =
                let ready =
                    lock gate (fun () ->
                        match callbacks with
                        | None -> None
                        | Some found ->
                            callbacks <- None

                            let outcome =
                                match crash with
                                | Some error -> Choice2Of2 error
                                | None ->
                                    match failure with
                                    | Some error -> Choice1Of2 (Error error)
                                    | None ->
                                        if Array.exists Option.isNone results then
                                            Choice3Of2 ()
                                        else
                                            Choice1Of2 (Ok (results |> Array.map Option.get |> Array.toList))

                            Some (found, outcome))

                match ready with
                | None -> ()

                | Some((succeed, fault, cancel), outcome) ->
                    match outcome with
                    | Choice1Of2 value -> succeed value
                    | Choice2Of2 error -> fault error
                    | Choice3Of2 () -> cancel (OperationCanceledException ())

            and pump () =
                lock gate (fun () ->
                    if not pumping then
                        pumping <- true

                        try
                            while not stopped && running < limit && pending.Count > 0 do
                                let index = pending.Dequeue ()
                                let source = CancellationTokenSource ()
                                actives.Add source
                                running <- running + 1

                                try
                                    Async.StartWithContinuations(
                                        check items.[index],
                                        (fun outcome -> completed index source outcome),
                                        (fun error -> broken source error),
                                        (fun _ -> abandoned source),
                                        Some source.Token)
                                with error ->
                                    broken source error
                        finally
                            pumping <- false)

            and advance () =
                pump ()

                let settled =
                    lock gate (fun () -> running = 0 && (stopped || pending.Count = 0))

                if settled then
                    finish ()

            and completed index source outcome =
                match outcome with
                | Ok value ->
                    lock gate (fun () ->
                        results.[index] <- Some value
                        running <- running - 1
                        actives.Remove source |> ignore)

                    advance ()

                | Error error ->
                    let sources =
                        lock gate (fun () ->
                            if Option.isNone failure then
                                failure <- Some error

                            stopped <- true
                            running <- running - 1
                            detach ())

                    for other in sources do
                        other.Cancel ()

                    advance ()

            and broken source error =
                let sources =
                    lock gate (fun () ->
                        if Option.isNone crash then
                            crash <- Some error

                        stopped <- true
                        running <- running - 1
                        detach ())

                for other in sources do
                    other.Cancel ()

                advance ()

            and abandoned source =
                lock gate (fun () ->
                    running <- running - 1
                    actives.Remove source |> ignore)

                advance ()

            use registration =
                token.Register(fun () ->
                    let sources =
                        lock gate (fun () ->
                            stopped <- true
                            detach ())

                    for other in sources do
                        other.Cancel ())

            return!
                Async.FromContinuations (fun (succeed, fault, cancel) ->
                    lock gate (fun () ->
                        callbacks <- Some (succeed, fault, cancel)
                        pump ())

                    advance ())
    }
