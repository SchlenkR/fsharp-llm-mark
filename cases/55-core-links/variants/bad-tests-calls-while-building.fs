module Solution

open System
open System.Threading

let traverseParallel limit (check: 'a -> Async<Result<'b, 'e>>) (items: 'a list) : Async<Result<'b list, 'e>> =
    let started = List.map check items

    async {
        let! outside = Async.CancellationToken
        use source = CancellationTokenSource.CreateLinkedTokenSource outside
        let failure = ref None

        let checkOne (item: Async<Result<'b, 'e>>) =
            async {
                match! item with
                | Ok value -> return Some value
                | Error error ->
                    Interlocked.CompareExchange(failure, Some error, None) |> ignore
                    source.Cancel()
                    return None
            }

        let running = Async.StartAsTask(Async.Parallel(List.map checkOne started, limit), cancellationToken = source.Token)

        try
            let! values = Async.AwaitTask running

            return
                match failure.Value with
                | Some error -> Error error
                | None -> Ok (values |> Array.choose id |> List.ofArray)
        with :? OperationCanceledException when failure.Value.IsSome ->
            return Error failure.Value.Value
    }
