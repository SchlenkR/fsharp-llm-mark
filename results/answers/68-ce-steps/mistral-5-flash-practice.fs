module Solution

open System
open System.Runtime.ExceptionServices

/// The state belonging to one start of a saga.  In particular, it is not
/// stored in the builder or in the saga value, so starts can overlap.
type internal ExecutionState() =
    let undos = ResizeArray<unit -> Async<unit>>()
    member _.Undos = undos

/// A saga is a description of work.  The function is called only when the
/// resulting Async is started.
type Saga<'a, 'e> = internal Saga of (ExecutionState -> Async<Result<'a, 'e>>)

/// A step has the same run-time representation as a saga.  This makes a step
/// usable wherever a saga is accepted by the computation expression.
type Step<'a, 'e> = Saga<'a, 'e>

module internal SagaImpl =
    let execute state (Saga work) = work state

    /// Undo down to, but not including, the supplied stack mark.  Removing an
    /// entry before awaiting it also makes the order explicit: the next undo
    /// function is not even called until this one has completed.
    let rollbackTo (state: ExecutionState) mark = async {
        while state.Undos.Count > mark do
            let index = state.Undos.Count - 1
            let undo = state.Undos[index]
            state.Undos.RemoveAt(index)
            do! undo ()
    }

    let rethrow (error: exn) : 'a =
        ExceptionDispatchInfo.Capture(error).Throw()
        Unchecked.defaultof<'a>

/// Run a saga.  Both the state and the call to the described work are inside
/// the Async, so merely calling run has no effects and every start is fresh.
module Saga =
    let run (saga: Saga<'a, 'e>) : Async<Result<'a, 'e>> = async {
        let state = ExecutionState()
        try
            let! result = SagaImpl.execute state saga
            match result with
            | Ok value ->
                return Ok value
            | Error error ->
                do! SagaImpl.rollbackTo state 0
                return Error error
        with error ->
            do! SagaImpl.rollbackTo state 0
            return SagaImpl.rethrow error
    }

/// Construct one compensatable step.  The undo function is wrapped in a
/// closure now, but is not invoked until rollback reaches this entry.
let step (action: Async<Result<'a, 'e>>) (undo: 'a -> Async<unit>) : Step<'a, 'e> =
    Saga(fun state -> async {
        let! result = action
        match result with
        | Ok value ->
            state.Undos.Add(fun () -> undo value)
            return Ok value
        | Error error ->
            return Error error
    })

type SagaBuilder() =
    member _.Return(value: 'a) : Saga<'a, 'e> =
        Saga(fun _ -> async.Return(Ok value))

    member _.ReturnFrom(source: Saga<'a, 'e>) : Saga<'a, 'e> =
        source

    member _.Zero() : Saga<unit, 'e> =
        Saga(fun _ -> async.Return(Ok ()))

    member _.Delay(body: unit -> Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun state -> async {
            let next = body ()
            return! SagaImpl.execute state next
        })

    member _.Bind(source: Saga<'a, 'e>, next: 'a -> Saga<'b, 'e>) : Saga<'b, 'e> =
        Saga(fun state -> async {
            let! result = SagaImpl.execute state source
            match result with
            | Error error -> return Error error
            | Ok value -> return! SagaImpl.execute state (next value)
        })

    member _.BindReturn(source: Saga<'a, 'e>, next: 'a -> 'b) : Saga<'b, 'e> =
        Saga(fun state -> async {
            let! result = SagaImpl.execute state source
            match result with
            | Error error -> return Error error
            | Ok value -> return Ok (next value)
        })

    member this.Combine(first: Saga<unit, 'e>, rest: Saga<'a, 'e>) : Saga<'a, 'e> =
        this.Bind(first, fun () -> rest)

    member _.TryWith(body: Saga<'a, 'e>, handler: exn -> Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun state -> async {
            let mark = state.Undos.Count
            try
                return! SagaImpl.execute state body
            with error ->
                do! SagaImpl.rollbackTo state mark
                return! SagaImpl.execute state (handler error)
        })

    member _.For(items: seq<'a>, body: 'a -> Saga<unit, 'e>) : Saga<unit, 'e> =
        Saga(fun state -> async {
            let enumerator = items.GetEnumerator()
            try
                let mutable running = true
                let mutable failure = None
                while running do
                    if enumerator.MoveNext() then
                        let! result = SagaImpl.execute state (body enumerator.Current)
                        match result with
                        | Ok () -> ()
                        | Error error ->
                            failure <- Some error
                            running <- false
                    else
                        running <- false
                match failure with
                | Some error -> return Error error
                | None -> return Ok ()
            finally
                enumerator.Dispose()
        })

let saga = SagaBuilder()
