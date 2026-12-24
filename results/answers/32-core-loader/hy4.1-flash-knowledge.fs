module Solution

open System
open System.Collections.Concurrent
open System.Collections.Generic
open System.Runtime.ExceptionServices
open System.Threading
open System.Threading.Tasks

[<Sealed>]
type private Key<'key when 'key : equality>(value: 'key) =
    member _.Value = value

    override _.Equals(other: obj) =
        match other with
        | :? Key<'key> as key -> value = key.Value
        | _ -> false

    override _.GetHashCode() =
        if isNull (box value) then 0 else hash value

    interface IEquatable<Key<'key>> with
        member _.Equals(other: Key<'key>) =
            not (isNull (box other)) && value = other.Value

type private LoadResult<'value> =
    | Success of 'value
    | Failure of ExceptionDispatchInfo

[<Sealed>]
type private Entry<'key, 'value when 'key : equality>
    (key: Key<'key>, entries: ConcurrentDictionary<Key<'key>, Entry<'key, 'value>>) =

    let completion =
        TaskCompletionSource<LoadResult<'value>>(TaskCreationOptions.RunContinuationsAsynchronously)

    let mutable started = 0

    member _.Task : Task<LoadResult<'value>> = completion.Task

    member this.Start(load: 'key -> Async<'value>) =
        if Interlocked.CompareExchange(&started, 1, 0) = 0 then
            let me = this

            let remove () =
                entries.TryRemove(KeyValuePair<Key<'key>, Entry<'key, 'value>>(key, me))
                |> ignore

            let fail (ex: Exception) =
                remove ()
                let dispatch =
                    if isNull ex then
                        ExceptionDispatchInfo.Capture(OperationCanceledException())
                    else
                        ExceptionDispatchInfo.Capture(ex)
                completion.TrySetResult(Failure dispatch) |> ignore

            try
                Async.StartWithContinuations(
                    load key,
                    (fun value -> completion.TrySetResult(Success value) |> ignore),
                    (fun ex -> fail ex),
                    (fun oce -> fail oce),
                    cancellationToken = CancellationToken.None
                )
            with ex ->
                fail ex

type Loader<'key, 'value when 'key : equality>(load: 'key -> Async<'value>) =
    let entries = ConcurrentDictionary<Key<'key>, Entry<'key, 'value>>()

    member _.GetAsync(key: 'key) : Async<'value> =
        async {
            let wrappedKey = Key<'key>(key)
            let entry = entries.GetOrAdd(wrappedKey, fun _ -> Entry<'key, 'value>(wrappedKey, entries))
            entry.Start(load)

            let! outcome = Async.AwaitTask entry.Task

            match outcome with
            | Success value -> return value
            | Failure dispatch ->
                dispatch.Throw()
                return Unchecked.defaultof<'value>
        }

[<CompilationRepresentation(CompilationRepresentationFlags.ModuleSuffix)>]
module Loader =
    let create (load: 'key -> Async<'value>) : Loader<'key, 'value> =
        Loader<'key, 'value>(load)

    let get (key: 'key) (loader: Loader<'key, 'value>) : Async<'value> =
        loader.GetAsync(key)
