module Solution

open System.Collections.Concurrent
open System.Collections.Generic
open System.Threading.Tasks

type Loader<'key, 'value when 'key: equality and 'key: not null> =
    private {
        Load: 'key -> Async<'value>
        Loads: ConcurrentDictionary<'key, Lazy<Task<'value>>>
    }

module Loader =
    let create load = { Load = load; Loads = ConcurrentDictionary() }

    let private start loader token key =
        async {
            try
                return! async.Delay (fun () -> loader.Load key)
            with error ->
                loader.Loads.TryRemove key |> ignore
                return raise error
        }
        |> fun work -> Async.StartAsTask(work, cancellationToken = token)

    let get key loader =
        async {
            let! token = Async.CancellationToken
            let load = loader.Loads.GetOrAdd(key, fun key -> lazy (start loader token key))
            return! load.Value.WaitAsync token |> Async.AwaitTask
        }
