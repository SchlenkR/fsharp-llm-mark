module Solution

open System
open System.Collections.Generic
open System.Threading.Tasks

type Loader<'key, 'value> = private {
    Load: 'key -> Async<'value>
    Gate: obj
    Cache: Dictionary<'key, TaskCompletionSource<'value>>
}

module Loader =

    let create (load: 'key -> Async<'value>) : Loader<'key, 'value> =
        {
            Load = load
            Gate = obj()
            Cache = Dictionary<'key, TaskCompletionSource<'value>>()
        }

    let get (key: 'key) (loader: Loader<'key, 'value>) : Async<'value> =
        async {
            let tcs =
                lock loader.Gate (fun () ->
                    match loader.Cache.TryGetValue(key) with
                    | true, existing -> existing
                    | false, _ ->
                        let created =
                            TaskCompletionSource<'value>(TaskCreationOptions.RunContinuationsAsynchronously)
                        loader.Cache.Add(key, created)
                        created)

            Async.Start(
                async {
                    try
                        let! value = loader.Load(key)
                        tcs.TrySetResult(value) |> ignore
                    with ex ->
                        lock loader.Gate (fun () ->
                            let mutable current = Unchecked.defaultof<TaskCompletionSource<'value>>
                            if loader.Cache.TryGetValue(key, &current) && Object.ReferenceEquals(current, tcs) then
                                loader.Cache.Remove(key) |> ignore)
                        tcs.TrySetException(ex) |> ignore
                },
                cancellationToken = None
            )

            return! Async.AwaitTask(tcs.Task)
        }
