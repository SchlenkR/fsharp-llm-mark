module Solution

open System
open System.Collections.Generic
open System.Threading
open System.Threading.Tasks

type Loader<'key, 'value> internal (load: 'key -> Async<'value>) =
    let gate = obj ()
    let entries =
        Dictionary<'key, TaskCompletionSource<Result<'value, exn>>>()

    member internal _.Start(key: 'key) =
        let entry, shouldStart =
            lock gate (fun () ->
                match entries.TryGetValue key with
                | true, existing -> existing, false
                | _ ->
                    let created =
                        TaskCompletionSource<Result<'value, exn>>(
                            TaskCreationOptions.RunContinuationsAsynchronously)

                    entries.Add(key, created)
                    created, true)

        if shouldStart then
            let removeEntry () =
                lock gate (fun () ->
                    match entries.TryGetValue key with
                    | true, current when Object.ReferenceEquals(current, entry) ->
                        entries.Remove key |> ignore
                    | _ -> ())

            let fail (error: exn) =
                removeEntry ()
                entry.TrySetResult(Error error) |> ignore

            try
                let computation = load key

                Async.StartWithContinuations(
                    computation,
                    (fun value -> entry.TrySetResult(Ok value) |> ignore),
                    fail,
                    (fun _ ->
                        removeEntry ()
                        entry.TrySetCanceled() |> ignore),
                    cancellationToken = CancellationToken.None)
            with error ->
                fail error

        entry.Task

module Loader =
    let create (load: 'key -> Async<'value>) : Loader<'key, 'value> =
        Loader(load)

    let get (key: 'key) (loader: Loader<'key, 'value>) : Async<'value> =
        async {
            let! outcome = loader.Start(key) |> Async.AwaitTask

            match outcome with
            | Ok value -> return value
            | Error error -> return raise error
        }
