module Solution

open System
open System.Collections.Concurrent
open System.Collections.Generic

type Entry<'value>() =
    let gate = obj()
    let mutable completed = false
    let mutable value = Unchecked.defaultof<'value>
    let mutable error: exn option = None
    let mutable waiters: list<exn option -> 'value -> unit> = []

    member _.AddWaiter(w: exn option -> 'value -> unit) =
        let notify =
            lock gate (fun () ->
                if completed then
                    match error with
                    | None ->
                        let v = value
                        Some (fun () -> w None v)
                    | Some e ->
                        Some (fun () -> w (Some e) Unchecked.defaultof)
                else
                    waiters <- w :: waiters
                    None)
        match notify with
        | Some f -> f ()
        | None -> ()

    member _.Complete(v: 'value) =
        let pending =
            lock gate (fun () ->
                if completed then
                    []
                else
                    completed <- true
                    value <- v
                    let ws = waiters
                    waiters <- []
                    ws)
        for w in pending do
            w None v

    member _.Fail(e: exn) =
        let pending =
            lock gate (fun () ->
                if completed then
                    []
                else
                    completed <- true
                    error <- Some e
                    let ws = waiters
                    waiters <- []
                    ws)
        for w in pending do
            w (Some e) Unchecked.defaultof

type Loader<'key, 'value when 'key: equality> =
    { Load: 'key -> Async<'value>
      Entries: ConcurrentDictionary<'key, Entry<'value>> }

module Loader =
    let create (load: 'key -> Async<'value>) : Loader<'key, 'value> =
        { Load = load
          Entries = ConcurrentDictionary() }

    let private startLoad (loader: Loader<'key, 'value>) (key: 'key) (entry: Entry<'value>) =
        Async.Start (
            async {
                try
                    let! v = loader.Load key
                    entry.Complete v
                with ex ->
                    loader.Entries.TryRemove(KeyValuePair(key, entry)) |> ignore
                    entry.Fail ex
            })

    let rec private acquire (loader: Loader<'key, 'value>) (key: 'key) : Entry<'value> =
        match loader.Entries.TryGetValue(key) with
        | true, e -> e
        | _ ->
            let e = Entry<'value>()
            match loader.Entries.TryAdd(key, e) with
            | true ->
                startLoad loader key e
                e
            | false -> acquire loader key

    let get (key: 'key) (loader: Loader<'key, 'value>) : Async<'value> =
        async {
            let entry = acquire loader key
            return! Async.FromContinuations(fun (cont, err, _) ->
                entry.AddWaiter(fun errOpt v ->
                    match errOpt with
                    | None -> cont v
                    | Some e -> err e))
        }
