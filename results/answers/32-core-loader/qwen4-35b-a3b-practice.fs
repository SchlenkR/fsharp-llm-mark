module Solution

open System.Collections.Concurrent
open System.Collections.Generic
open System.Threading
open System.Threading.Tasks

/// A loader that caches what it has loaded and never loads the same key twice at the same time.
type Loader<'key, 'value when 'key : equality>(load: 'key -> Async<'value>) =
    let sources = ConcurrentDictionary<'key, TaskCompletionSource<'value>>()
    let gate = obj()

    /// Runs the given load function for a key.
    member _.Load(key: 'key) : Async<'value> = load key

    /// Returns the shared source for a key and whether the caller must start the load.
    member private this.Acquire(key: 'key) : TaskCompletionSource<'value> * bool =
        lock gate (fun () ->
            match sources.TryGetValue key with
            | true, source -> source, false
            | _ ->
                let source = TaskCompletionSource<'value>(TaskCreationOptions.RunContinuationsAsynchronously)
                sources.[key] <- source
                source, true)

    /// Drops the entry for a key, but only if it is still the given one.
    member private this.Forget(key: 'key, source: TaskCompletionSource<'value>) : unit =
        sources.TryRemove(KeyValuePair.Create(key, source)) |> ignore

    /// Gets the value for a key, loading it at most once while it is running or afterwards.
    member this.Get(key: 'key) : Async<'value> =
        async {
            let source, isNew = this.Acquire key
            if isNew then
                let computation : Async<'value> =
                    try
                        load key
                    with
                    | ex -> async { return raise ex }
                Async.StartWithContinuations(
                    computation,
                    (fun value -> source.TrySetResult value |> ignore),
                    (fun error ->
                        this.Forget(key, source)
                        source.TrySetException error |> ignore),
                    (fun cancelled ->
                        this.Forget(key, source)
                        source.TrySetException cancelled |> ignore),
                    CancellationToken.None)
            return! Async.AwaitTask source.Task
        }

module Loader =
    /// Creates a loader from a load function.
    let create (load: 'key -> Async<'value>) : Loader<'key, 'value> = Loader(load)

    /// Gets the value for a key from a loader.
    let get (key: 'key) (loader: Loader<'key, 'value>) : Async<'value> = loader.Get key
