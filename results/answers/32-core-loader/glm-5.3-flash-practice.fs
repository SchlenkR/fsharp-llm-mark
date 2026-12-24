module Solution

open System
open System.Collections.Concurrent
open System.Threading
open System.Threading.Tasks

type Loader<'key, 'value when 'key: equality> internal (load: 'key -> Async<'value>) =
    let cache = ConcurrentDictionary<'key, Lazy<Task<'value>>>()

    member _.Get(key: 'key) : Async<'value> =
        async {
            let entry =
                cache.GetOrAdd(
                    key,
                    fun k ->
                        Lazy<Task<'value>>(
                            System.Func<Task<'value>>(fun () ->
                                let task = Async.StartAsTask (load k)
                                task.ContinueWith(
                                    new Action<Task<'value>>(fun t ->
                                        if t.IsFaulted then
                                            let mutable removed = Unchecked.defaultof<Lazy<Task<'value>>>
                                            let found, stored = cache.TryGetValue(k)
                                            if found && Object.ReferenceEquals(stored.Value, t) then
                                                cache.TryRemove(k, &removed) |> ignore),
                                    TaskContinuationOptions.ExecuteSynchronously)
                                |> ignore
                                task),
                            LazyThreadSafetyMode.ExecutionAndPublication
                        )
                )
            let task = entry.Force()
            return! Async.AwaitTask task
        }

module Loader =
    let create (load: 'key -> Async<'value>) : Loader<'key, 'value> =
        Loader<'key, 'value>(load)

    let get (key: 'key) (loader: Loader<'key, 'value>) : Async<'value> =
        loader.Get(key)
