module Solution

open System
open System.Collections.Concurrent
open System.Threading
open System.Threading.Tasks

/// What the loader keeps for one key: either the value that has been loaded,
/// or the signal that the one load for the key is under way.
type private Entry<'value> =
    | Done of 'value
    | Pending of TaskCompletionSource<'value>

/// A loader that keeps what it has loaded and never loads the same key twice
/// at the same time.
type Loader<'key, 'value when 'key: equality> =
    private { Load: 'key -> Async<'value>
              Entries: ConcurrentDictionary<'key, Entry<'value>> }

/// Functions on loaders.
module Loader =

    /// Creates a loader that loads values with the given function.
    let create (load: 'key -> Async<'value>) : Loader<'key, 'value> =
        { Load = load
          Entries = ConcurrentDictionary<'key, Entry<'value>>() }

    /// Runs the one load for a key. Every call waiting on the signal gets the
    /// outcome of the load. A value is kept for later calls; a failure is
    /// forgotten, so the next call for the key starts a new load. The load runs
    /// on its own and cannot be cancelled: it goes on even when waiting calls
    /// are cancelled.
    let private runLoad (loader: Loader<'key, 'value>) (key: 'key) (signal: TaskCompletionSource<'value>) : unit =
        Async.Start(
            async {
                try
                    let! value = loader.Load key
                    signal.SetResult value
                    loader.Entries.TryUpdate(key, Done value, Pending signal) |> ignore
                with exn ->
                    signal.SetException exn
                    loader.Entries.TryRemove(key) |> ignore
            },
            cancellationToken = CancellationToken.None)

    /// Gets the value for a key. The returned computation joins the load that is
    /// running for the key, takes the value that has been loaded, or starts the
    /// one load for the key. Nothing is loaded before the computation is started,
    /// and starting it again asks the loader again.
    let get (key: 'key) (loader: Loader<'key, 'value>) : Async<'value> =
        async {
            match loader.Entries.TryGetValue(key) with
            | true, Done value -> return value
            | true, Pending signal -> return! Async.AwaitTask signal.Task
            | false, _ ->
                let fresh = TaskCompletionSource<'value>(TaskCreationOptions.RunContinuationsAsynchronously)
                match loader.Entries.GetOrAdd(key, (fun _ -> Pending fresh)) with
                | Done value -> return value
                | Pending signal ->
                    // Only the call whose signal was stored starts the load, so
                    // exactly one load runs for the key even when many calls race.
                    if Object.ReferenceEquals(signal, fresh) then
                        runLoad loader key signal
                    return! Async.AwaitTask signal.Task
        }
