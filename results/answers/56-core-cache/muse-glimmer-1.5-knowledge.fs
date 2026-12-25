module Solution

open System
open System.Collections.Generic
open System.Threading
open System.Threading.Tasks

type Loader<'key, 'value when 'key: equality> =
    {
        Load: 'key -> Async<'value>
        Gate: obj
        Entries: Dictionary<'key, TaskCompletionSource<'value>>
    }

module Loader =
    let private removeEntry<'key, 'value when 'key: equality> (loader: Loader<'key, 'value>) (key: 'key) (tcs: TaskCompletionSource<'value>) : unit =
        lock loader.Gate (fun () ->
            match loader.Entries.TryGetValue(key) with
            | true, existing when Object.ReferenceEquals(existing, tcs) ->
                loader.Entries.Remove(key) |> ignore
            | _ -> ())

    let private startLoad<'key, 'value when 'key: equality> (loader: Loader<'key, 'value>) (key: 'key) (tcs: TaskCompletionSource<'value>) : unit =
        let taskOpt =
            try
                Some (Async.StartAsTask(loader.Load key, cancellationToken = CancellationToken.None))
            with ex ->
                removeEntry loader key tcs
                tcs.TrySetException(ex) |> ignore
                None

        match taskOpt with
        | None -> ()
        | Some task ->
            Async.Start(
                async {
                    try
                        let! value = Async.AwaitTask(task, false)
                        tcs.TrySetResult(value) |> ignore
                    with ex ->
                        removeEntry loader key tcs
                        tcs.TrySetException(ex) |> ignore
                },
                cancellationToken = CancellationToken.None
            )

    let create<'key, 'value when 'key: equality> (load: 'key -> Async<'value>) : Loader<'key, 'value> =
        { Load = load
          Gate = obj ()
          Entries = Dictionary<'key, TaskCompletionSource<'value>>() }

    let get<'key, 'value when 'key: equality> (key: 'key) (loader: Loader<'key, 'value>) : Async<'value> =
        async {
            let tcs, shouldStart =
                lock loader.Gate (fun () ->
                    match loader.Entries.TryGetValue(key) with
                    | true, existing -> existing, false
                    | false, _ ->
                        let newTcs = TaskCompletionSource<'value>(TaskCreationOptions.RunContinuationsAsynchronously)
                        loader.Entries.Add(key, newTcs)
                        newTcs, true
                )

            if shouldStart then
                startLoad loader key tcs

            let! value = Async.AwaitTask(tcs.Task, true)
            return value
        }
