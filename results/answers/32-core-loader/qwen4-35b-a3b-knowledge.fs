module Solution

open System
open System.Collections.Generic
open System.Threading.Tasks

/// A memoizing loader.
///
/// At most one load is ever in flight for a given key: the first request for a key
/// starts the load, every other request for that key (while the load is running or
/// after it has finished) observes the very same value. Failed loads are forgotten,
/// so the next request for the key starts the load again. Loads of different keys
/// never wait for each other, no thread is ever blocked, and cancelling one waiting
/// call leaves the load and the other callers untouched.
type Loader<'key, 'value when 'key: equality> =
    { Load : 'key -> Async<'value>
      Pending : Dictionary<'key, Task<'value>>
      Sync : obj }

module Loader =

    /// Creates a loader around the asynchronous function `load`.
    /// Nothing is loaded until `get` is asked for a key and its `Async` is started.
    let create (load : 'key -> Async<'value>) : Loader<'key, 'value> =
        { Load = load
          Pending = Dictionary<'key, Task<'value>>(EqualityComparer<'key>.Default)
          Sync = obj() }

    let private forget (loader : Loader<'key, 'value>) (key : 'key) =
        lock loader.Sync (fun () -> loader.Pending.Remove(key) |> ignore)

    /// Returns the value loaded for `key`, starting the load when it is not already
    /// loaded or being loaded. Every caller of the same key shares one load.
    let get (key : 'key) (loader : Loader<'key, 'value>) : Async<'value> =
        async {
            let pending =
                lock loader.Sync <| fun () ->
                    match loader.Pending.TryGetValue(key) with
                    | true, task -> task
                    | _ ->
                        let source =
                            TaskCompletionSource<'value>(TaskCreationOptions.RunContinuationsAsynchronously)

                        loader.Pending.[key] <- source.Task

                        try
                            Async.StartWithContinuations(
                                loader.Load key,
                                (fun value -> source.TrySetResult(value) |> ignore),
                                (fun error ->
                                    forget loader key
                                    source.TrySetException([| error |]) |> ignore),
                                (fun cancelled ->
                                    forget loader key
                                    source.TrySetCanceled(cancelled.CancellationToken) |> ignore))
                        with error ->
                            forget loader key
                            reraise()

                        source.Task

            return! Async.AwaitTask(pending)
        }
