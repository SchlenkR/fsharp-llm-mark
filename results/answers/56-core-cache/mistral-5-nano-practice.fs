module Solution

open System
open System.Collections.Generic
open System.Threading
open System.Threading.Tasks

[<Struct>]
type private LoaderKey<'key>(value: 'key) =
    member _.Value = value

type private LoaderKeyComparer<'key when 'key : equality>() =
    interface IEqualityComparer<LoaderKey<'key>> with
        member _.Equals(x, y) =
            LanguagePrimitives.GenericEquality x.Value y.Value

        member _.GetHashCode(x) =
            let value = x.Value
            if obj.ReferenceEquals(box value, null) then 0
            else LanguagePrimitives.GenericHash value

type private LoaderEntry<'value>() =
    let completion =
        TaskCompletionSource<'value>(TaskCreationOptions.RunContinuationsAsynchronously)

    let mutable startAction: unit -> unit = Unchecked.defaultof<_>
    let mutable started = 0

    member _.SetStartAction(action: unit -> unit) = startAction <- action

    member _.Start() =
        if Interlocked.CompareExchange(&started, 1, 0) = 0 then
            startAction()
    member _.Task = completion.Task
    member _.Succeed(value: 'value) = completion.TrySetResult(value) |> ignore
    member _.Fail(error: exn) = completion.TrySetException(error) |> ignore

type Loader<'key, 'value when 'key : equality> internal (load: 'key -> Async<'value>) =
    let gate = obj ()
    let entries =
        Dictionary<LoaderKey<'key>, LoaderEntry<'value>>(LoaderKeyComparer<'key>())

    let remove (key: LoaderKey<'key>) (entry: LoaderEntry<'value>) =
        lock gate (fun () ->
            match entries.TryGetValue key with
            | true, current when obj.ReferenceEquals(current, entry) ->
                entries.Remove key |> ignore
            | _ -> ())

    let fail (key: LoaderKey<'key>) entry (error: exn) =
        remove key entry
        entry.Fail error

    let start (key: LoaderKey<'key>) (entry: LoaderEntry<'value>) =
        try
            let computation =
                async {
                    let! value = load key.Value
                    return value
                }

            // The load has its own lifetime, rather than a waiter's cancellation token.
            Async.StartWithContinuations(
                computation,
                (fun value -> entry.Succeed value),
                (fun (error: exn) -> fail key entry error),
                (fun (error: OperationCanceledException) -> fail key entry error),
                cancellationToken = CancellationToken.None)
        with error ->
            fail key entry error

    member internal _.Get(key: 'key) : Async<'value> =
        async {
            let key = LoaderKey<'key>(key)

            let entry =
                lock gate (fun () ->
                    match entries.TryGetValue key with
                    | true, entry -> entry
                    | false, _ ->
                        let entry = LoaderEntry<'value>()
                        entry.SetStartAction(fun () -> start key entry)
                        entries.Add(key, entry)
                        entry)

            try
                entry.Start()
            with error ->
                fail key entry error

            return! Async.AwaitTask entry.Task
        }

module Loader =
    let create (load: 'key -> Async<'value>) : Loader<'key, 'value> =
        Loader(load)

    let get (key: 'key) (loader: Loader<'key, 'value>) : Async<'value> =
        loader.Get(key)
