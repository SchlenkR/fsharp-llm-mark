module Solution

open System
open System.Collections.Generic
open System.Threading
open System.Threading.Tasks

let traverseParallel (limit: int) (check: 'a -> Async<Result<'b, 'e>>) (items: 'a list) : Async<Result<'b list, 'e>> =
    async {
        let arr = Array.ofList items
        let n = arr.Length
        if n = 0 then
            return Ok []
        else
            let outerToken = Async.CurrentCancellationToken()
            use cts = CancellationTokenSource.CreateLinkedTokenSource(outerToken)
            let token = cts.Token
            let results : Result<'b, 'e> option array = Array.create n None
            let running = Dictionary<int, Task<Result<'b, 'e>>>()
            let mutable next = 0
            let mutable finished = false
            let mutable finalResult : Result<'b, 'e> option = None

            let rec loop () : Async<Result<'b, 'e>> =
                async {
                    // Start up to limit, in order, if no error has occurred.
                    while next < n && running.Count < limit && not finished do
                        let idx = next
                        next <- next + 1
                        let task = Async.StartAsTask(check arr.[idx], cancellationToken = token)
                        running.[idx] <- task
                    if running.Count = 0 then
                        if next >= n then
                            return Ok [ for r in results -> match r with Some (Ok v) -> v | _ -> failwith "unreachable" ]
                        else
                            // Should not happen when limit >= 1, but guard.
                            return Ok []
                    else
                        let! completed = Async.AwaitTask(Task.WhenAny(running.Values))
                        // Find index of completed task.
                        let mutable foundIdx = -1
                        for kv in running do
                            if obj.ReferenceEquals(kv.Value, completed) then
                                foundIdx <- kv.Key
                        if foundIdx < 0 then
                            // Fallback: should not happen.
                            return Ok []
                        running.Remove(foundIdx) |> ignore
                        // If task was cancelled due to external cancellation, propagate.
                        if completed.IsCanceled then
                            return! Async.AwaitTask completed
                        elif completed.IsFaulted then
                            // Cancel others and propagate the exception.
                            try cts.Cancel() with _ -> ()
                            return! Async.AwaitTask completed
                        else
                            let res = completed.Result
                            results.[foundIdx] <- Some res
                            match res with
                            | Error e ->
                                try cts.Cancel() with _ -> ()
                                return Error e
                            | Ok _ ->
                                return! loop ()
                }
            return! loop ()
    }
