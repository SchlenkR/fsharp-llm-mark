module Solution

open System.Collections.Generic
open System.Threading
open System.Threading.Tasks

type Loader<'key, 'value when 'key : equality> internal (load: 'key -> Async<'value>) =
    let entries = Dictionary<'key, TaskCompletionSource<'value>>()
    let gate = obj()

    member internal _.Load = load
    member internal _.Entries = entries
    member internal _.Gate = gate

module Loader =
    let create load = Loader(load)

    let get key (loader: Loader<'key, 'value>) =
        async {
            let entry, isNew =
                lock loader.Gate (fun () ->
                    match loader.Entries.TryGetValue key with
                    | true, entry -> entry, false
                    | _ ->
                        let entry =
                            TaskCompletionSource<'value>(
                                TaskCreationOptions.RunContinuationsAsynchronously)
                        loader.Entries.Add(key, entry)
                        entry, true)

            if isNew then
                let run =
                    async {
                        try
                            let! value = loader.Load key
                            entry.TrySetResult value |> ignore
                        with error ->
                            lock loader.Gate (fun () ->
                                match loader.Entries.TryGetValue key with
                                | true, current when obj.ReferenceEquals(current, entry) ->
                                    loader.Entries.Remove key |> ignore
                                | _ -> ())
                            entry.TrySetException error |> ignore
                    }
                Async.Start(run, cancellationToken = CancellationToken.None)

            let! value = Async.AwaitTask entry.Task
            return value
        }
