module Solution

open System
open System.Collections.Concurrent
open System.Threading
open System.Threading.Tasks

type Loader<'key, 'value when 'key : equality> =
    private
        { load : 'key -> Async<'value>
          cache : ConcurrentDictionary<'key, Lazy<Task<'value>>> }

[<RequireQualifiedAccess>]
module Loader =

    let create (load : 'key -> Async<'value>) : Loader<'key, 'value> =
        { load = load
          cache = ConcurrentDictionary<'key, Lazy<Task<'value>>>() }

    let get (key : 'key) (loader : Loader<'key, 'value>) : Async<'value> =
        async {
            let entry =
                loader.cache.GetOrAdd(
                    key,
                    Lazy<_>(fun () ->
                        Async.StartAsTask(loader.load key, cancellationToken = CancellationToken.None),
                        LazyThreadSafetyMode.ExecutionAndPublication))
            let! ct = Async.CancellationToken
            return! Async.AwaitTask (entry.Value, ct)
        }
