module Solution

open System
open System.Collections.Concurrent
open System.Collections.Generic
open System.Runtime.ExceptionServices
open System.Threading.Tasks

type Loader<'key, 'value when 'key: equality and 'key: not null> =
    private {
        Load: 'key -> Async<'value>
        Loads: ConcurrentDictionary<'key, Lazy<Task<'value>>>
    }

let private rethrow (error: exn) : 'a =
    ExceptionDispatchInfo.Throw error
    Unchecked.defaultof<'a>

module Loader =
    let create load = { Load = load; Loads = ConcurrentDictionary() }

    let private start loader key =
        async {
            try
                return! async.Delay (fun () -> loader.Load key)
            with error ->
                loader.Loads.TryRemove key |> ignore
                return rethrow error
        }
        |> Async.StartAsTask

    let get key loader =
        async {
            let! token = Async.CancellationToken
            let load = loader.Loads.GetOrAdd(key, fun key -> lazy (start loader key))

            try
                return! load.Value.WaitAsync token |> Async.AwaitTask
            with :? AggregateException as error when error.InnerExceptions.Count = 1 ->
                return rethrow error.InnerException
        }
