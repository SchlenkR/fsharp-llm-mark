module Solution

open System
open System.Collections.Generic
open System.Runtime.ExceptionServices
open System.Threading
open System.Threading.Tasks
open Microsoft.FSharp.Collections

type private Entry<'value> =
    { Completion: TaskCompletionSource<Result<'value, exn>> }

type Loader<'key, 'value when 'key : equality> internal (load: 'key -> Async<'value>) =
    let gate = obj ()
    let entries = Dictionary<'key, Entry<'value>>(HashIdentity.Structural)

    let remove (key: 'key) (entry: Entry<'value>) =
        lock gate (fun () ->
            match entries.TryGetValue(key) with
            | true, current when Object.ReferenceEquals(current, entry) ->
                entries.Remove(key) |> ignore
            | _ -> ())

    let fail (key: 'key) (entry: Entry<'value>) (error: exn) =
        remove key entry
        entry.Completion.TrySetResult(Error error) |> ignore

    let start (key: 'key) (entry: Entry<'value>) =
        try
            let computation = async { return! load key }
            Async.StartWithContinuations(
                computation,
                (fun value -> entry.Completion.TrySetResult(Ok value) |> ignore),
                (fun (error: exn) -> fail key entry error),
                (fun (cancelled: OperationCanceledException) ->
                    fail key entry (cancelled :> exn)),
                cancellationToken = CancellationToken.None)
        with error ->
            fail key entry error

    member internal _.Get(key: 'key) : Async<'value> =
        async {
            let! cancellationToken = Async.CancellationToken
            let mutable entry = Unchecked.defaultof<Entry<'value>>
            let mutable startLoad = false

            lock gate (fun () ->
                match entries.TryGetValue(key) with
                | true, existing ->
                    entry <- existing
                | _ ->
                    let created: Entry<'value> =
                        { Completion =
                            TaskCompletionSource<Result<'value, exn>>(
                                TaskCreationOptions.RunContinuationsAsynchronously) }
                    entry <- created
                    entries.Add(key, created)
                    startLoad <- true)

            if startLoad then
                start key entry

            let waiting = entry.Completion.Task.WaitAsync(cancellationToken)
            let! outcome = Async.AwaitTask waiting

            match outcome with
            | Ok value -> return value
            | Error error ->
                ExceptionDispatchInfo.Capture(error).Throw()
                return Unchecked.defaultof<'value>
        }

module Loader =
    let create (load: 'key -> Async<'value>) : Loader<'key, 'value> =
        new Loader<'key, 'value>(load)

    let get (key: 'key) (loader: Loader<'key, 'value>) : Async<'value> =
        loader.Get(key)
