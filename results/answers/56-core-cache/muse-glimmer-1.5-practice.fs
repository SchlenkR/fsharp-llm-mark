module Solution

open System
open System.Collections.Generic
open System.Threading
open System.Threading.Tasks

type Loader<'key, 'value when 'key : equality> =
    { Load: 'key -> Async<'value>
      Gate: obj
      Entries: ResizeArray<'key * TaskCompletionSource<'value>> }

module Loader =
    let create (load: 'key -> Async<'value>) : Loader<'key, 'value> when 'key : equality =
        { Load = load
          Gate = obj ()
          Entries = ResizeArray<'key * TaskCompletionSource<'value>>() }

    let get (key: 'key) (loader: Loader<'key, 'value>) : Async<'value> when 'key : equality =
        async {
            let tcs, isNew =
                lock loader.Gate (fun () ->
                    let found =
                        loader.Entries
                        |> Seq.tryFind (fun (k, _) -> k = key)

                    match found with
                    | Some (_, existing) -> existing, false
                    | None ->
                        let tcs =
                            TaskCompletionSource<'value>(TaskCreationOptions.RunContinuationsAsynchronously)

                        loader.Entries.Add(key, tcs)
                        tcs, true)

            if isNew then
                let runner =
                    async {
                        try
                            let! value = loader.Load key
                            tcs.TrySetResult(value) |> ignore
                        with ex ->
                            lock loader.Gate (fun () ->
                                let index =
                                    loader.Entries
                                    |> Seq.tryFindIndex (fun (_, t) -> obj.ReferenceEquals(t, tcs))

                                match index with
                                | Some i -> loader.Entries.RemoveAt(i)
                                | None -> ())

                            tcs.TrySetException(ex) |> ignore
                    }

                Async.Start(runner, cancellationToken = CancellationToken.None)

            let! value = Async.AwaitTask tcs.Task
            return value
        }
