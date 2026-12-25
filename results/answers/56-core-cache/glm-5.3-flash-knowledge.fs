module Solution

open System
open System.Collections.Concurrent
open System.Threading

// The state of the one load that exists for a key: running, finished with a
// value (which is kept as the cached result), or finished with an exception
// (which is not kept).
[<NoEquality; NoComparison>]
type private FlightState<'value> =
    | Running
    | Done of 'value
    | Failed of exn

// One load for one key. Waiting calls register a delivery callback here and
// are resolved exactly once: by the load finishing, or by their own
// cancellation, which leaves the flight untouched for the other waiters.
[<NoEquality; NoComparison>]
type private Flight<'value> =
    { mutable state: FlightState<'value>
      mutable waiters: (Choice<'value, exn> -> unit) list
      gate: obj }

    member flight.TryGetSuccess() : 'value option =
        match flight.state with
        | Done value -> Some value
        | _ -> None

    // Returns Some result if the load has already finished, otherwise the
    // callback is queued and None is returned.
    member flight.Register(deliver: Choice<'value, exn> -> unit) : Choice<'value, exn> option =
        lock flight.gate (fun () ->
            match flight.state with
            | Running ->
                flight.waiters <- deliver :: flight.waiters
                None
            | Done value -> Some (Choice1Of2 value)
            | Failed exn -> Some (Choice2Of2 exn))

    // Finishes the flight and hands the result to every waiter that has not
    // already left through cancellation. Delivery happens outside the lock.
    member flight.Complete(result: Choice<'value, exn>) : unit =
        let toNotify =
            lock flight.gate (fun () ->
                match flight.state with
                | Running ->
                    flight.state <-
                        (match result with
                         | Choice1Of2 value -> Done value
                         | Choice2Of2 exn -> Failed exn)
                    let pending = flight.waiters
                    flight.waiters <- []
                    pending
                | _ -> [])
        for deliver in toNotify do
            try
                deliver result
            with _ ->
                ()

// Wait for the shared outcome of a flight. A waiting call ends at once when
// its own cancellation token fires; the flight and its load go on, and the
// other waiters still receive the load's outcome.
let private awaitFlight (ct: CancellationToken) (flight: Flight<'value>) : Async<'value> =
    Async.FromContinuations(fun (cont, econt, ccont) ->
        let gate = obj ()
        let mutable resolved = false
        let mutable registration : CancellationTokenRegistration option = None
        let dispose () =
            match registration with
            | Some reg ->
                try
                    reg.Dispose()
                with _ ->
                    ()
            | None -> ()
        // Resolve this wait exactly once, either with the flight's outcome or
        // with cancellation, never with both.
        let resolve (deliver: unit -> unit) : unit =
            let won =
                lock gate (fun () ->
                    if resolved then
                        false
                    else
                        resolved <- true
                        dispose ()
                        true)
            if won then
                deliver ()
        let deliverResult (result: Choice<'value, exn>) : unit =
            resolve (fun () ->
                match result with
                | Choice1Of2 value -> cont value
                | Choice2Of2 exn -> econt exn)
        let cancel () : unit =
            resolve (fun () -> ccont (OperationCanceledException()))
        if ct.IsCancellationRequested then
            cancel ()
        else
            let reg = ct.Register(fun () -> cancel ())
            lock gate (fun () -> registration <- Some reg)
            match flight.Register(deliverResult) with
            | Some result -> deliverResult result
            | None -> ()
    )

[<NoEquality; NoComparison>]
type Loader<'key, 'value when 'key : equality> = private {
    load: 'key -> Async<'value>
    flights: ConcurrentDictionary<'key, Flight<'value>>
}

// Run the load once for a freshly installed flight, on the thread pool and
// under no cancellation token, so a load always runs to completion even when
// every waiter is cancelled. A failed load is dropped from the table so the
// next get starts a new one; a successful load stays as the cached value.
let private startLoad (loader: Loader<'key, 'value>) (key: 'key) (flight: Flight<'value>) : unit =
    let table = loader.flights
    let runLoad =
        async {
            try
                let! value = loader.load key
                return Choice1Of2 value
            with exn ->
                return Choice2Of2 exn
        }
    let computation =
        async {
            let! result = runLoad
            match result with
            | Choice1Of2 value -> flight.Complete (Choice1Of2 value)
            | Choice2Of2 exn ->
                table.TryRemove(key) |> ignore
                flight.Complete (Choice2Of2 exn)
            return ()
        }
    Async.Start(computation, cancellationToken = CancellationToken.None)

let private awaitValue (loader: Loader<'key, 'value>) (key: 'key) (ct: CancellationToken) : Async<'value> =
    async {
        match loader.flights.TryGetValue(key) with
        | true, flight ->
            match flight.TryGetSuccess() with
            | Some value -> return value
            | None -> return! awaitFlight ct flight
        | false, _ ->
            let fresh =
                { state = Running
                  waiters = []
                  gate = obj () }
            let existing = loader.flights.GetOrAdd(key, fresh)
            if Object.ReferenceEquals(existing, fresh) then
                startLoad loader key existing
            return! awaitFlight ct existing
    }

module Loader =

    let create (load: 'key -> Async<'value>) : Loader<'key, 'value> =
        { load = load
          flights = ConcurrentDictionary<'key, Flight<'value>>() }

    let get (key: 'key) (loader: Loader<'key, 'value>) : Async<'value> =
        async {
            let! ct = Async.CancellationToken
            return! awaitValue loader key ct
        }
