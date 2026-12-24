module Solution

open System
open System.Collections.Generic
open System.Threading
open System.Threading.Tasks

type internal LoadCell<'value> =
    { Completion: TaskCompletionSource<'value> }

type Loader<'key, 'value when 'key : equality> internal (load: 'key -> Async<'value>) =
    let gate = obj()
    let cells = Dictionary<'key, LoadCell<'value>>()

    let fail (key: 'key) (cell: LoadCell<'value>) (error: exn) =
        lock gate (fun () ->
            match cells.TryGetValue(key) with
            | true, current when Object.ReferenceEquals(current, cell) ->
                cells.Remove(key) |> ignore
            | _ -> ())
        cell.Completion.TrySetException(error) |> ignore

    let start (key: 'key) (cell: LoadCell<'value>) =
        try
            Async.StartWithContinuations(
                load key,
                (fun value -> cell.Completion.TrySetResult(value) |> ignore),
                (fun error -> fail key cell error),
                (fun error -> fail key cell error),
                cancellationToken = CancellationToken.None)
        with error ->
            fail key cell error

    member internal _.Cell(key: 'key) =
        let mutable toStart = None
        let cell =
            lock gate (fun () ->
                match cells.TryGetValue(key) with
                | true, existing -> existing
                | false, _ ->
                    let created =
                        { Completion =
                            TaskCompletionSource<'value>(
                                TaskCreationOptions.RunContinuationsAsynchronously) }
                    cells.Add(key, created)
                    toStart <- Some created
                    created)
        match toStart with
        | Some created -> start key created
        | None -> ()
        cell

    member internal this.Get(key: 'key) : Async<'value> =
        async {
            let cell = this.Cell(key)
            let! cancellationToken = Async.CancellationToken
            return! Async.AwaitTask(cell.Completion.Task.WaitAsync(cancellationToken))
        }

module Loader =
    let create (load: 'key -> Async<'value>) : Loader<'key, 'value> =
        Loader<'key, 'value>(load)

    let get (key: 'key) (loader: Loader<'key, 'value>) : Async<'value> =
        loader.Get(key)
