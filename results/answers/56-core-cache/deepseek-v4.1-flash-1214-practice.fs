module Solution

open System
open System.Collections.Generic
open System.Threading
open System.Threading.Tasks

type private LoadResult<'value> =
    | Loaded of 'value
    | Failed of exn

type private KeyBox<'key when 'key : equality> =
    | NullKey
    | Key of 'key

type private Shared<'value>() =
    let tcs =
        TaskCompletionSource<LoadResult<'value>>(TaskCreationOptions.RunContinuationsAsynchronously)

    member _.Task = tcs.Task
    member _.TrySetResult(result: LoadResult<'value>) = tcs.TrySetResult(result)

type Loader<'key, 'value when 'key : equality>(load: 'key -> Async<'value>) =
    let gate = obj()
    let cache = Dictionary<KeyBox<'key>, 'value>(HashIdentity.Structural)
    let inflight = Dictionary<KeyBox<'key>, Shared<'value>>(HashIdentity.Structural)

    let toKeyBox (key: 'key) =
        if obj.ReferenceEquals(box key, null) then NullKey else Key key

    let awaitShared (shared: Shared<'value>) : Async<'value> =
        async {
            let! ct = Async.CancellationToken

            return!
                Async.FromContinuations(fun (success, error, cancel) ->
                    let mutable state = 0

                    let complete action =
                        if Interlocked.CompareExchange(&state, 1, 0) = 0 then
                            action ()

                    let registration =
                        ct.Register(fun () ->
                            complete (fun () -> cancel (OperationCanceledException(ct))))

                    shared.Task.ContinueWith(fun (task: Task<LoadResult<'value>>) ->
                        registration.Dispose()

                        match task.Result with
                        | Loaded value -> complete (fun () -> success value)
                        | Failed ex -> complete (fun () -> error ex))
                    |> ignore)
        }

    let startLoad (key: 'key) (keyBox: KeyBox<'key>) (shared: Shared<'value>) =
        let computation =
            async {
                try
                    let! result =
                        async {
                            try
                                let! value = load key
                                return Loaded value
                            with ex ->
                                return Failed ex
                        }

                    lock gate (fun () ->
                        match result with
                        | Loaded value -> cache.[keyBox] <- value
                        | Failed _ -> ()

                        match inflight.TryGetValue keyBox with
                        | true, current when obj.ReferenceEquals(current, shared) ->
                            inflight.Remove keyBox |> ignore
                        | _ -> ())

                    shared.TrySetResult result |> ignore
                with ex ->
                    try
                        lock gate (fun () ->
                            match inflight.TryGetValue keyBox with
                            | true, current when obj.ReferenceEquals(current, shared) ->
                                inflight.Remove keyBox |> ignore
                            | _ -> ())
                    with _ -> ()

                    shared.TrySetResult(Failed ex) |> ignore
            }

        try
            Async.Start(computation, cancellationToken = CancellationToken.None)
        with ex ->
            try
                lock gate (fun () ->
                    match inflight.TryGetValue keyBox with
                    | true, current when obj.ReferenceEquals(current, shared) ->
                        inflight.Remove keyBox |> ignore
                    | _ -> ())
            with _ -> ()

            shared.TrySetResult(Failed ex) |> ignore

    member this.Get(key: 'key) : Async<'value> =
        async {
            let! ct = Async.CancellationToken

            if ct.IsCancellationRequested then
                return!
                    Async.FromContinuations(fun (_, _, cancel) ->
                        cancel (OperationCanceledException(ct)))
            else
                let keyBox = toKeyBox key

                let cached, shared, start =
                    lock gate (fun () ->
                        match cache.TryGetValue keyBox with
                        | true, value -> Some value, None, false
                        | _ ->
                            match inflight.TryGetValue keyBox with
                            | true, existing -> None, Some existing, false
                            | _ ->
                                let created = Shared<'value>()
                                inflight.[keyBox] <- created
                                None, Some created, true)

                match cached, shared with
                | Some value, _ -> return value
                | None, Some s ->
                    if start then
                        startLoad key keyBox s

                    return! awaitShared s
                | None, None -> return failwith "Unreachable loader state."
        }

module Loader =
    let create (load: 'key -> Async<'value>) : Loader<'key, 'value> =
        Loader<'key, 'value>(load)

    let get (key: 'key) (loader: Loader<'key, 'value>) : Async<'value> =
        loader.Get key
