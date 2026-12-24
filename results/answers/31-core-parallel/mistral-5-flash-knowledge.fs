module Solution

open System
open System.Threading
open System.Threading.Tasks

let traverseParallel (limit: int) (check: 'a -> Async<Result<'b, 'e>>) (items: 'a list) : Async<Result<'b list, 'e>> =
    async {
        let! outerToken = Async.CancellationToken
        let input = List.toArray items
        let count = input.Length

        if count = 0 then
            return Ok []
        else
            use localCancellation = new CancellationTokenSource()
            use linkedCancellation =
                CancellationTokenSource.CreateLinkedTokenSource(outerToken, localCancellation.Token)

            let completion =
                TaskCompletionSource<Result<'b list, 'e>>(TaskCreationOptions.RunContinuationsAsynchronously)

            let gate = obj()
            let values = Array.zeroCreate<'b> count
            let mutable next = 0
            let mutable active = 0
            let mutable completed = 0
            let mutable stopped = false

            let cancelRunning () =
                try
                    localCancellation.Cancel()
                with _ ->
                    ()

            let stop () =
                lock gate (fun () ->
                    if stopped then
                        false
                    else
                        stopped <- true
                        true)

            let rec pump () =
                let mutable again = true

                while again do
                    let mutable didStart = false

                    lock gate (fun () ->
                        if not stopped
                           && not linkedCancellation.Token.IsCancellationRequested
                           && active < limit
                           && next < count then
                            let index = next
                            next <- next + 1
                            active <- active + 1

                            let work = async {
                                return! check input[index]
                            }

                            Async.Start(
                                work,
                                linkedCancellation.Token,
                                (fun result -> completeOne index result),
                                (fun ex -> failWithException ex),
                                (fun () -> cancelComputation()))
                            didStart <- true
                        else
                            again <- false)

                    if not didStart then
                        again <- false

            and completeOne index result =
                match result with
                | Error error ->
                    if stop () then
                        cancelRunning ()
                        completion.TrySetResult(Error error) |> ignore

                | Ok value ->
                    let mutable allSucceeded = false

                    lock gate (fun () ->
                        if not stopped then
                            values[index] <- value
                            active <- active - 1
                            completed <- completed + 1

                            if completed = count then
                                stopped <- true
                                allSucceeded <- true)

                    if allSucceeded then
                        completion.TrySetResult(Ok (Array.toList values)) |> ignore
                    else
                        pump ()

            and failWithException ex =
                if stop () then
                    cancelRunning ()
                    completion.TrySetException(ex) |> ignore

            and cancelComputation () =
                if stop () then
                    cancelRunning ()
                    completion.TrySetCanceled() |> ignore

            use registration = outerToken.Register(fun () -> cancelComputation())

            pump ()
            return! Async.AwaitTask completion.Task
    }
