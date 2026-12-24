module Solution

open System.Collections.Concurrent
open System.Collections.Generic
open System.Threading
open System.Threading.Tasks

[<Struct>]
type private Key<'key when 'key: equality> =
    { Value: 'key }

type Loader<'key, 'value when 'key: equality>(load: 'key -> Async<'value>) =
    let entries = ConcurrentDictionary<Key<'key>, TaskCompletionSource<'value>>()

    member private _.GetOrStart(boxedKey: Key<'key>, key: 'key) : TaskCompletionSource<'value> =
        let rec loop () =
            match entries.TryGetValue boxedKey with
            | true, tcs -> tcs
            | false, _ ->
                let tcs = TaskCompletionSource<'value>(TaskCreationOptions.RunContinuationsAsynchronously)
                if entries.TryAdd(boxedKey, tcs) then
                    let run =
                        async {
                            try
                                let! value = load key
                                tcs.TrySetResult(value) |> ignore
                            with ex ->
                                let current =
                                    entries
                                    :> ICollection<KeyValuePair<Key<'key>, TaskCompletionSource<'value>>>
                                current.Remove(KeyValuePair(boxedKey, tcs)) |> ignore
                                tcs.TrySetException(ex) |> ignore
                                tcs.Task.Exception |> ignore
                        }
                    Async.Start(run, CancellationToken.None)
                    tcs
                else
                    loop ()

        loop ()

    member internal loader.GetAsync(key: 'key) : Async<'value> =
        async {
            let boxedKey = { Value = key }
            let tcs = loader.GetOrStart(boxedKey, key)
            return! Async.AwaitTask tcs.Task
        }

[<CompilationRepresentation(CompilationRepresentationFlags.ModuleSuffix)>]
module Loader =
    let create<'key, 'value when 'key: equality> (load: 'key -> Async<'value>) : Loader<'key, 'value> =
        Loader<'key, 'value>(load)

    let get<'key, 'value when 'key: equality> (key: 'key) (loader: Loader<'key, 'value>) : Async<'value> =
        loader.GetAsync(key)
