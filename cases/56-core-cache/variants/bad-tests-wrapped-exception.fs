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

    let private start loader key =
        async {
            try
                return! async.Delay (fun () -> loader.Load key)
            with error ->
                loader.Loads.TryRemove key |> ignore
                return raise error
        }
        |> Async.StartAsTask

    let get key loader =
        async {
            let! token = Async.CancellationToken
            let load = loader.Loads.GetOrAdd(key, fun key -> lazy (start loader key))
            return! load.Value.WaitAsync token |> Async.AwaitTask
        }
