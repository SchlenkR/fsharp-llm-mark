module Solution

open System
open System.Collections.Concurrent
open System.Collections.Generic
open System.Threading
open System.Threading.Tasks

/// Wraps a key so that even null keys can be stored in a dictionary,
/// using F# structural equality.
[<Struct; CustomEquality; NoComparison>]
type private KeyBox<'key when 'key: equality>(key: 'key) =
    member _.Value = key
    override _.Equals(other: obj) =
        match other with
        | :? KeyBox<'key> as other ->
            LanguagePrimitives.GenericEqualityComparer.Equals(key, other.Value)
        | _ -> false
    override _.GetHashCode() =
        LanguagePrimitives.GenericEqualityComparer.GetHashCode(key)

type Loader<'key, 'value when 'key: equality> internal (load: 'key -> Async<'value>) =
    let entries = ConcurrentDictionary<KeyBox<'key>, Lazy<Task<'value>>>()

    member internal _.GetTask(key: 'key) : Task<'value> =
        let boxedKey = KeyBox(key)
        let entry =
            entries.GetOrAdd(
                boxedKey,
                fun k ->
                    let mutable self: Lazy<Task<'value>> = Unchecked.defaultof<_>
                    let tcs = TaskCompletionSource<'value>(TaskCreationOptions.RunContinuationsAsynchronously)
                    self <-
                        Lazy<Task<'value>>(
                            (fun () ->
                                let computation =
                                    async {
                                        try
                                            let! value = load k.Value
                                            tcs.TrySetResult(value) |> ignore
                                        with ex ->
                                            // Remove the failed entry before publishing the failure,
                                            // so a retry after the failure always starts a fresh load.
                                            entries.TryRemove(KeyValuePair(k, self)) |> ignore
                                            tcs.TrySetException(ex) |> ignore
                                            tcs.Task.Exception |> ignore
                                    }
                                try
                                    Async.Start(computation, CancellationToken.None)
                                with ex ->
                                    entries.TryRemove(KeyValuePair(k, self)) |> ignore
                                    tcs.TrySetException(ex) |> ignore
                                    tcs.Task.Exception |> ignore
                                tcs.Task),
                            LazyThreadSafetyMode.ExecutionAndPublication
                        )
                    self
            )
        entry.Value

module Loader =
    let create (load: 'key -> Async<'value>) : Loader<'key, 'value> =
        Loader<'key, 'value>(load)

    let get (key: 'key) (loader: Loader<'key, 'value>) : Async<'value> =
        async {
            // GetTask runs only when this Async is started, and each start asks the loader again.
            let! task =
                Async.FromContinuations(fun (cont, econt, _) ->
                    try
                        cont (loader.GetTask(key))
                    with ex ->
                        econt ex)
            return! Async.AwaitTask task
        }
