module Solution

open System
open System.Collections.Generic

/// Run a batch of undo actions one after another, in the given order.
let private sequential (undos: Async<unit>[]) : Async<unit> =
    let rec go (index: int) : Async<unit> =
        if index >= undos.Length then
            async { return () }
        else
            async {
                do! undos.[index]
                return! go (index + 1)
            }
    go 0

/// The journal of one run. A saga and every saga nested inside it share it, so a
/// failure anywhere can undo everything that completed, newest step first.
[<Sealed>]
type Journal() =
    let pending = List<Async<unit>>()

    member internal .Count: int = pending.Count

    member internal .Record(undo: Async<unit>) : unit =
        pending.Add undo

    /// Undo every recorded step after `mark` (newest first) and forget them.
    member internal .Unwind(mark: int) : Async<unit> =
        let count = pending.Count - mark
        if count <= 0 then
            async { return () }
        else
            let batch = Array.zeroCreate<Async<unit>> count
            for index in 0 .. count - 1 do
                batch.[index] <- pending.[pending.Count - 1]
                pending.RemoveAt(pending.Count - 1)
            sequential batch

/// A saga: given the journal of the current run, perform its steps and produce a
/// result. Building a saga only builds this function; nothing runs until the
/// returned Async is started, and it runs again on every start.
type SagaWork<'a, 'e> = Journal -> Async<Result<'a, 'e>>

[<Sealed>]
type SagaBuilder() =
    member _.Return(value: 'T) : SagaWork<'T, 'E> =
        fun _ -> async { return Ok value }

    member _.ReturnFrom(work: SagaWork<'T, 'E>) : SagaWork<'T, 'E> =
        work

    member _.Zero() : SagaWork<unit, 'E> =
        fun _ -> async { return Ok () }

    member _.Bind(work: SagaWork<'T, 'E>, binder: 'T -> SagaWork<'U, 'E>) : SagaWork<'U, 'E> =
        fun journal ->
            async {
                let! result = work journal
                match result with
                | Ok value -> return! (binder value) journal
                | Error error -> return Error error
            }

    member _.Combine(first: SagaWork<'T, 'E>, second: SagaWork<'U, 'E>) : SagaWork<'U, 'E> =
        fun journal ->
            async {
                let! result = first journal
                match result with
                | Ok _ -> return! second journal
                | Error error -> return Error error
            }

    member _.Delay(build: unit -> SagaWork<'T, 'E>) : SagaWork<'T, 'E> =
        fun journal -> (build ()) journal

    member _.TryWith(work: SagaWork<'T, 'E>, handler: exn -> SagaWork<'T, 'E>) : SagaWork<'T, 'E> =
        fun journal ->
            async {
                let mark = journal.Count
                try
                    let! result = work journal
                    return result
                with
                | error ->
                    do! journal.Unwind mark
                    return! (handler error) journal
            }

    member _.TryFinally(work: SagaWork<'T, 'E>, compensation: unit -> unit) : SagaWork<'T, 'E> =
        fun journal ->
            async {
                try
                    let! result = work journal
                    return result
                finally
                    compensation ()
            }

/// The saga computation expression.
let saga = SagaBuilder()

/// Describe one step: run `action`, and if it succeeds remember how to undo it
/// with `undo`. A failing step is never undone.
let step (action: Async<Result<'a, 'e>>) (undo: 'a -> Async<unit>) : SagaWork<'a, 'e> =
    fun journal ->
        async {
            let! result = action
            match result with
            | Ok value -> return (journal.Record (undo value); Ok value)
            | Error error -> return Error error
        }

module Saga =
    /// Run a saga. The first failing action ends it and becomes the result; every
    /// completed step is undone, newest first, before the result comes back. If the
    /// saga throws, completed steps are undone and the exception is re-raised.
    let run (work: SagaWork<'a, 'e>) : Async<Result<'a, 'e>> =
        async {
            let journal = Journal()
            let! result =
                async {
                    try
                        let! value = work journal
                        return value
                    with
                    | error ->
                        do! journal.Unwind 0
                        raise error
                }
            match result with
            | Ok value -> return Ok value
            | Error error ->
                do! journal.Unwind 0
                return Error error
        }
