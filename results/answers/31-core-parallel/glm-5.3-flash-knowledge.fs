module Solution

open System
open System.Threading
open System.Threading.Tasks

let traverseParallel (limit: int) (check: 'a -> Async<Result<'b, 'e>>) (items: 'a list) : Async<Result<'b list, 'e>> =
    async {
        if limit < 1 then
            return failwith "limit must be at least 1"
        else
            let items = Array.ofList items
            let n = items.Length
            let results = Array.zeroCreate<'b> n
            let nextIndex = ref 0
            let firstError = ref None : Result<'b, 'e> option ref
            let errorLock = obj ()
            let cts = new CancellationTokenSource()
            let gate = new SemaphoreSlim(min limit n, max 1 (min limit n))

            let setError (e: 'e) =
                lock errorLock (fun () ->
                    if firstError.Value.IsNone then firstError.Value <- Some (Error e))

            let worker () =
                async {
                    let mutable go = true
                    while go do
                        let idx =
                            lock errorLock (fun () ->
                                if firstError.Value.IsSome || nextIndex.Value >= n then
                                    -1
                                else
                                    let i = nextIndex.Value
                                    nextIndex.Value <- i + 1
                                    i)
                        if idx < 0 then
                            go <- false
                        else
                            do! Async.SwitchToThreadPool()
                            try
                                let! r = check items[idx]
                                match r with
                                | Ok v -> results[idx] <- v
                                | Error e ->
                                    setError e
                                    cts.Cancel()
                                    go <- false
                            with
                            | :? OperationCanceledException -> go <- false
                            | ex ->
                                setError (ex :?> 'e |> fun _ -> Unchecked.defaultof<'e>) |> ignore
                                go <- false
                                reraise()
                }

            let runAll =
                async {
                    let workers =
                        [ 1 .. min limit (max n 1) ]
                        |> List.map (fun _ -> worker () |> Async.StartAsTask :> Task)
                    do! Task.WhenAll(workers) |> Async.AwaitTask
                }

            try
                use! _holder = Async.OnCancel(fun () -> cts.Cancel())
                do! runAll
            finally
                gate.Dispose() |> ignore

            match firstError.Value with
            | Some (Error e) -> return Error e
            | _ ->
                if nextIndex.Value < n then
                    return failwith "cancelled"
                else
                    return Ok (List.ofArray results)
}
