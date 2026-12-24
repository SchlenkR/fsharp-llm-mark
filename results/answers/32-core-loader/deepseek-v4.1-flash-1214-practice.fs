module Solution

open System
open System.Collections.Generic
open System.Threading
open System.Threading.Tasks
open Microsoft.FSharp.Control
open Microsoft.FSharp.Collections

type internal Entry<'value> =
    { Tcs : TaskCompletionSource<Result<'value, exn>> }

type internal KeyWrapper<'key> =
    | NullKey
    | KeyValue of 'key

type Loader<'key, 'value when 'key : equality> internal (load: 'key -> Async<'value>) =
    let entries = Dictionary<KeyWrapper<'key>, Entry<'value>>(HashIdentity.Structural<KeyWrapper<'key>>)
    let gate = obj()

    member internal _.Load = load
    member internal _.Entries = entries
    member internal _.Gate = gate

module Loader =

    let create (load: 'key -> Async<'value>) : Loader<'key, 'value> =
        Loader<'key, 'value>(load)

    let private awaitEntry (entry: Entry<'value>) : Async<'value> =
        async {
            let! ct = Async.CancellationToken

            if ct.IsCancellationRequested then
                return! Async.FromContinuations(fun (_, _, cancel) ->
                    cancel (OperationCanceledException(ct)))
            else
                return! Async.FromContinuations(fun (success, error, cancel) ->
                    let mutable completed = 0

                    let finish (action: unit -> unit) =
                        if Interlocked.Exchange(&completed, 1) = 0 then
                            action ()

                    let registration =
                        ct.Register(fun () ->
                            finish (fun () -> cancel (OperationCanceledException(ct))))

                    entry.Tcs.Task.ContinueWith(fun (t: Task<Result<'value, exn>>) ->
                        registration.Dispose()

                        if t.IsCanceled then
                            finish (fun () -> cancel (OperationCanceledException()))
                        elif t.IsFaulted then
                            finish (fun () -> error (t.Exception.GetBaseException()))
                        else
                            match t.Result with
                            | Ok value -> finish (fun () -> success value)
                            | Error exn -> finish (fun () -> error exn))
                    |> ignore)
        }

    let get (key: 'key) (loader: Loader<'key, 'value>) : Async<'value> =
        async {
            let! ct = Async.CancellationToken

            if ct.IsCancellationRequested then
                return! Async.FromContinuations(fun (_, _, cancel) ->
                    cancel (OperationCanceledException(ct)))
            else
                let wrappedKey =
                    if obj.ReferenceEquals(key, null) then NullKey
                    else KeyValue key

                let entry, isNew =
                    lock loader.Gate (fun () ->
                        match loader.Entries.TryGetValue wrappedKey with
                        | true, existing -> existing, false
                        | _ ->
                            let tcs =
                                TaskCompletionSource<Result<'value, exn>>(
                                    TaskCreationOptions.RunContinuationsAsynchronously)

                            let created = { Tcs = tcs }
                            loader.Entries.[wrappedKey] <- created
                            created, true)

                if isNew then
                    let removeEntry () =
                        lock loader.Gate (fun () ->
                            match loader.Entries.TryGetValue wrappedKey with
                            | true, current when obj.ReferenceEquals(current, entry) ->
                                loader.Entries.Remove wrappedKey |> ignore
                            | _ -> ())

                    try
                        let computation =
                            async {
                                do! Async.SwitchToThreadPool()
                                return! loader.Load key
                            }

                        Async.StartWithContinuations(
                            computation,
                            (fun value -> entry.Tcs.TrySetResult(Ok value) |> ignore),
                            (fun exn ->
                                removeEntry ()
                                entry.Tcs.TrySetResult(Error exn) |> ignore),
                            (fun oce ->
                                removeEntry ()
                                entry.Tcs.TrySetResult(Error (oce :> exn)) |> ignore),
                            cancellationToken = CancellationToken.None)
                    with exn ->
                        removeEntry ()
                        entry.Tcs.TrySetResult(Error exn) |> ignore

                return! awaitEntry entry
        }
