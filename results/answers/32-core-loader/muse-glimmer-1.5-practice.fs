module Solution

open System
open System.Collections.Concurrent
open System.Threading
open System.Threading.Tasks

type Loader<'key, 'value when 'key : equality> =
    { Load: 'key -> Async<'value>
      Gate: obj
      Entries: ConcurrentDictionary<'key, TaskCompletionSource<'value>> }

module Loader =
    let create (load: 'key -> Async<'value>) : Loader<'key, 'value> =
        { Load = load
          Gate = obj ()
          Entries = ConcurrentDictionary<'key, TaskCompletionSource<'value>>() }

    let get (key: 'key) (loader: Loader<'key, 'value>) : Async<'value> =
        async {
            let entry =
                lock loader.Gate (fun () ->
                    match loader.Entries.TryGetValue(key) with
                    | true, existing -> existing
                    | _ ->
                        let tcs = TaskCompletionSource<'value>(TaskCreationOptions.RunContinuationsAsynchronously)
                        loader.Entries.[key] <- tcs
                        // Start load in background, independent of any waiter.
                        let work =
                            async {
                                try
                                    let! v = loader.Load key
                                    tcs.TrySetResult(v) |> ignore
                                with ex ->
                                    // Evict before completing so next get retries.
                                    // Remove only if still this entry.
                                    lock loader.Gate (fun () ->
                                        match loader.Entries.TryGetValue(key) with
                                        | true, existing when obj.ReferenceEquals(existing, tcs) ->
                                            loader.Entries.TryRemove(key) |> ignore
                                        | _ -> ())
                                    tcs.TrySetException(ex) |> ignore
                            }
                        Async.Start(work, cancellationToken = CancellationToken.None)
                        tcs)
            return! Async.AwaitTask entry.Task
        }
