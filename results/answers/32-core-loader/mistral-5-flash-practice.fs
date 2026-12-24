module Solution

open System
open System.Collections.Concurrent
open System.Collections.Generic
open System.Threading
open System.Threading.Tasks

type private Attempt<'value>() =
    let completion =
        TaskCompletionSource<'value>(TaskCreationOptions.RunContinuationsAsynchronously)

    member _.Task = completion.Task
    member _.Succeed(value: 'value) = completion.TrySetResult(value) |> ignore
    member _.Fail(error: exn) = completion.TrySetException(error) |> ignore

type Loader<'key, 'value when 'key : equality> internal (load: 'key -> Async<'value>) =
    let attempts = ConcurrentDictionary<'key, Attempt<'value>>()

    member private this.Start(key: 'key, attempt: Attempt<'value>) =
        let fail (error: exn) =
            // Only remove this attempt. A newer attempt may already have been installed.
            attempts.TryRemove(KeyValuePair(key, attempt)) |> ignore
            attempt.Fail(error)

        try
            let work = load key
            Async.StartWithContinuations(
                work,
                (fun value -> attempt.Succeed(value)),
                fail,
                (fun error -> fail error),
                cancellationToken = CancellationToken.None
            )
        with error ->
            fail error

    member internal this.Get(key: 'key) =
        async {
            let created = Attempt<'value>()
            let attempt = attempts.GetOrAdd(key, created)

            if Object.ReferenceEquals(attempt, created) then
                this.Start(key, attempt)

            // AwaitTask cancellation affects only this waiter, not the shared load.
            return! Async.AwaitTask attempt.Task
        }

module Loader =
    let create (load: 'key -> Async<'value>) : Loader<'key, 'value> =
        Loader<'key, 'value>(load)

    let get (key: 'key) (loader: Loader<'key, 'value>) : Async<'value> =
        loader.Get(key)
