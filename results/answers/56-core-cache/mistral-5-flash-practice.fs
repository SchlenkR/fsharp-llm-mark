module Solution

open System
open System.Collections.Concurrent
open System.Collections.Generic
open System.Threading
open System.Threading.Tasks

/// A loader caches successful loads by key and shares each in-flight load.
type Loader<'key, 'value when 'key : equality> internal (load: 'key -> Async<'value>) =
    let entries = ConcurrentDictionary<ValueOption<'key>, TaskCompletionSource<'value>>()

    member internal _.Load = load
    member internal _.Entries = entries

module Loader =
    let create (load: 'key -> Async<'value>) : Loader<'key, 'value> =
        Loader<'key, 'value>(load)

    let get (key: 'key) (loader: Loader<'key, 'value>) : Async<'value> =
        async {
            let! cancellationToken = Async.CancellationToken
            let candidate =
                TaskCompletionSource<'value>(TaskCreationOptions.RunContinuationsAsynchronously)

            // GetOrAdd chooses exactly one candidate. Only its creator starts a load;
            // candidates which lost the race have not started any work.
            // ValueSome is a non-null struct dictionary key even when key is null.
            let dictionaryKey = ValueSome key
            let entry = loader.Entries.GetOrAdd(dictionaryKey, candidate)

            if Object.ReferenceEquals(entry, candidate) then
                let fail (error: exn) =
                    // Remove precisely this attempt, before publishing its failure.
                    // A later get can therefore start a fresh attempt immediately.
                    loader.Entries.TryRemove(
                        KeyValuePair<ValueOption<'key>, TaskCompletionSource<'value>>(dictionaryKey, entry))
                    |> ignore
                    entry.TrySetException(error) |> ignore

                try
                    // The shared load has no caller's cancellation token. Waiters can
                    // consequently be cancelled without cancelling the load itself.
                    Async.StartWithContinuations(
                        async { return! loader.Load key },
                        (fun value -> entry.TrySetResult(value) |> ignore),
                        fail,
                        fail,
                        cancellationToken = CancellationToken.None)
                with error ->
                    // Also handle a failure to start the shared workflow.
                    fail error

            // WaitAsync cancels only this wait, not the shared completion/task.
            return! Async.AwaitTask(entry.Task.WaitAsync(cancellationToken))
        }
