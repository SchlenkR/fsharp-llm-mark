module Solution

open System
open System.Collections.Concurrent
open System.Collections.Generic
open System.Threading
open System.Threading.Tasks
open Microsoft.FSharp.Core
open Microsoft.FSharp.Control

[<Sealed>]
type internal KeyBox<'key>(key: 'key) =
    member internal _.Key = key

    override _.Equals(obj: obj) =
        match obj with
        | :? KeyBox<'key> as other ->
            EqualityComparer<'key>.Default.Equals(key, other.Key)
        | _ -> false

    override _.GetHashCode() =
        if isNull (box key) then 0
        else EqualityComparer<'key>.Default.GetHashCode(key)

    interface IEquatable<KeyBox<'key>> with
        member _.Equals(other: KeyBox<'key>) =
            not (isNull (box other))
            && EqualityComparer<'key>.Default.Equals(key, other.Key)

[<Sealed>]
type Loader<'key, 'value> internal (load: 'key -> Async<'value>) =
    let entries = ConcurrentDictionary<KeyBox<'key>, TaskCompletionSource<'value>>()

    member internal _.Load = load
    member internal _.Entries = entries

[<CompilationRepresentation(CompilationRepresentationFlags.ModuleSuffix)>]
module Loader =
    let create (load: 'key -> Async<'value>) : Loader<'key, 'value> =
        Loader<'key, 'value>(load)

    let private startLoad
        (loader: Loader<'key, 'value>)
        (key: 'key)
        (keyBox: KeyBox<'key>)
        (tcs: TaskCompletionSource<'value>) =
        let completionGate = [| 0 |]

        let succeed (value: 'value) =
            if Interlocked.Exchange(&completionGate.[0], 1) = 0 then
                tcs.TrySetResult(value) |> ignore

        let fail (ex: exn) =
            if Interlocked.Exchange(&completionGate.[0], 1) = 0 then
                loader.Entries.TryRemove(keyBox) |> ignore
                tcs.TrySetException(ex) |> ignore

        let cancel () =
            if Interlocked.Exchange(&completionGate.[0], 1) = 0 then
                loader.Entries.TryRemove(keyBox) |> ignore
                tcs.TrySetCanceled() |> ignore

        let handleResult result =
            match result with
            | Choice1Of2 value -> succeed value
            | Choice2Of2 ex -> fail ex

        let computation =
            async {
                try
                    let! value = loader.Load key
                    return Choice1Of2 value
                with ex ->
                    return Choice2Of2 ex
            }

        try
            Async.StartWithContinuations(
                computation,
                handleResult,
                fail,
                cancel,
                cancellationToken = CancellationToken.None
            )
        with ex ->
            fail ex

    let private completeFromTask<'T>
        (task: Task<'T>)
        (cont: 'T -> unit)
        (econt: exn -> unit)
        (ccont: OperationCanceledException -> unit) =
        if task.IsFaulted then
            let exceptions = task.Exception.InnerExceptions
            if exceptions.Count = 1 then
                econt exceptions.[0]
            else
                econt (AggregateException(exceptions) :> exn)
        elif task.IsCanceled then
            ccont (OperationCanceledException("The load was canceled."))
        else
            cont task.Result

    let private awaitTask<'T> (task: Task<'T>) : Async<'T> =
        async {
            let! ct = Async.CancellationToken
            return!
                Async.FromContinuations(fun (cont, econt, ccont) ->
                    let gate = [| 0 |]

                    let finish action =
                        if Interlocked.Exchange(&gate.[0], 1) = 0 then
                            action ()

                    let finishFromTask (t: Task<'T>) =
                        finish (fun () -> completeFromTask t cont econt ccont)

                    if task.IsCompleted then
                        finishFromTask task
                    else
                        let mutable registration = Unchecked.defaultof<CancellationTokenRegistration>
                        let mutable continuationToken = CancellationToken.None

                        let cancel () =
                            if Interlocked.Exchange(&gate.[0], 1) = 0 then
                                registration.Unregister() |> ignore
                                ccont (OperationCanceledException(ct))

                        if ct.CanBeCanceled then
                            try
                                registration <- ct.Register(fun () -> cancel ())
                                continuationToken <- ct
                                if ct.IsCancellationRequested then
                                    cancel ()
                            with :? ObjectDisposedException ->
                                continuationToken <- CancellationToken.None
                                if ct.IsCancellationRequested then
                                    cancel ()

                        let startContinuation token =
                            task.ContinueWith(
                                (fun (t: Task<'T>) ->
                                    registration.Unregister() |> ignore
                                    finishFromTask t
                                ),
                                token,
                                TaskContinuationOptions.ExecuteSynchronously,
                                TaskScheduler.Default
                            )
                            |> ignore

                        if Volatile.Read(&gate.[0]) = 0 then
                            try
                                startContinuation continuationToken
                            with :? ObjectDisposedException ->
                                startContinuation CancellationToken.None
                        else
                            registration.Unregister() |> ignore
                )
        }

    let get (key: 'key) (loader: Loader<'key, 'value>) : Async<'value> =
        async {
            let wrappedKey = KeyBox<'key>(key)
            let mutable result = Unchecked.defaultof<TaskCompletionSource<'value>>
            let mutable found = false

            while not found do
                match loader.Entries.TryGetValue(wrappedKey) with
                | true, existing ->
                    result <- existing
                    found <- true
                | false, _ ->
                    let created =
                        TaskCompletionSource<'value>(TaskCreationOptions.RunContinuationsAsynchronously)

                    if loader.Entries.TryAdd(wrappedKey, created) then
                        startLoad loader key wrappedKey created
                        result <- created
                        found <- true

            return! awaitTask (result.Task)
        }
