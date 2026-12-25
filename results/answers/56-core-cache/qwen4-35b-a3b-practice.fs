module Solution

open System
open System.Collections.Concurrent
open System.Threading

/// Shared state for one key: the outcome of the single load and the waiters.
type Entry<'value>() =
    let gate = obj ()
    let mutable state : Choice<'value, exn> option = None
    let mutable waiters : (Choice<'value, exn> -> unit) list = []
    let mutable started = false

    /// Returns true for the one caller that must start the load.
    member _.TryStart () =
        lock gate (fun () ->
            if started then
                false
            else
                started <- true
                true)

    /// Adds a waiter, or returns the finished outcome right away.
    member x.AddWaiter (cont : Choice<'value, exn> -> unit) =
        lock gate (fun () ->
            match state with
            | Some result -> Some result
            | None ->
                waiters <- cont :: waiters
                None)

    member x.RemoveWaiter (cont : Choice<'value, exn> -> unit) =
        lock gate (fun () ->
            waiters <- waiters |> List.filter (fun w -> not (Object.ReferenceEquals (w, cont))))

    /// Hands the outcome to every waiter and remembers it.
    member x.Complete (result : Choice<'value, exn>) =
        let ws =
            lock gate (fun () ->
                state <- Some result
                let ws = waiters
                waiters <- []
                ws)
        for w in ws do
            w result

    /// Waits for the outcome. Cancelling this call only drops this waiter;
    /// the load itself is untouched.
    member x.Await () =
        async {
            let! ct = Async.CancellationToken
            return! Async.FromContinuations (fun (cont, err, cnc) ->
                let mutable called = false
                let tryClaim () =
                    lock gate (fun () ->
                        if called then
                            false
                        else
                            called <- true
                            true)
                let mutable reg = Unchecked.defaultof<CancellationTokenRegistration>
                let deliver result =
                    if tryClaim () then
                        reg.Dispose ()
                        match result with
                        | Choice1Of2 v -> cont v
                        | Choice2Of2 e -> err e
                let waiter = deliver
                match x.AddWaiter waiter with
                | Some result -> deliver result
                | None ->
                    reg <-
                        ct.Register (fun () ->
                            x.RemoveWaiter waiter
                            if tryClaim () then
                                cnc (OperationCanceledException ()))
                    if called then
                        reg.Dispose ()
                ())
        }

/// A loader that keeps what it has loaded and never loads the same key twice
/// at the same time.
type Loader<'key, 'value when 'key: equality> internal (load : 'key -> Async<'value>) =
    let entries = ConcurrentDictionary<'key, Entry<'value>> ()
    member internal x.Load = load
    member internal x.Entries = entries

module Loader =
    /// Creates a loader around the given load function.
    let create (load : 'key -> Async<'value>) : Loader<'key, 'value> when 'key: equality =
        Loader (load)

    /// Gets the value for a key. The first call starts the load; later calls
    /// share its outcome. A failed load is not kept: the next call loads again.
    let get (key : 'key) (loader : Loader<'key, 'value>) : Async<'value> when 'key: equality =
        async {
            let entry = loader.Entries.GetOrAdd (key, fun _ -> Entry<'value> ())
            if entry.TryStart () then
                Async.StartWithContinuations (
                    loader.Load key,
                    (fun v -> entry.Complete (Choice1Of2 v)),
                    (fun e ->
                        loader.Entries.TryRemove (System.Collections.Generic.KeyValuePair (key, entry)) |> ignore
                        entry.Complete (Choice2Of2 e)),
                    (fun _ -> ()),
                    CancellationToken.None)
            return! entry.Await ()
        }
