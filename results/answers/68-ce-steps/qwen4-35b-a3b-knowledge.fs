module Solution

open System

/// The undo log of a single run of a saga.
///
/// Every run gets its own log, so a saga can be run again and again and runs may
/// overlap. Each completed step pushes its undo action. When a run ends with an
/// Error or throws, the log is walked backwards and the undo actions are run one
/// after the other, the last completed step first.
type Trail() =

    let stack = ResizeArray<unit -> Async<unit>>()

    /// How many steps have been completed.
    member _.Count: int = stack.Count

    /// Records the undo action of a completed step.
    member _.Push(undo: unit -> Async<unit>): unit = stack.Add(undo)

    /// Runs the undo actions of the steps completed after 'mark', the last one
    /// first. The undo action of a step is only started when the one before it
    /// has finished, and it is never started before its turn comes.
    member _.UndoTo(mark: int): Async<unit> =
        let takeAndUndo (index: int): Async<unit> =
            let undo = stack.[index]
            stack.RemoveAt(index)
            undo ()
        let rec loop (index: int): Async<unit> =
            async {
                if index >= mark then
                    do! takeAndUndo index
                    return! loop (index - 1)
                else
                    return ()
            }
        loop (stack.Count - 1)

/// An Async that fails with the given exception object.
let failWith (error: exn): Async<'a> = raise error

/// A saga: steps that can be taken back.
///
/// A saga is only a description of work. Nothing happens until it is run and the
/// returned Async is started.
type SagaComputation<'a, 'e>(run: Trail -> Async<Result<'a, 'e>>) =

    /// Runs the saga against the undo log of one run.
    member _.Run: Trail -> Async<Result<'a, 'e>> = run

/// Builds sagas written with the 'saga' computation expression.
type SagaBuilder() =

    /// A saga that succeeds with 'value'.
    member _.Return(value: 'a): SagaComputation<'a, 'e> =
        SagaComputation(fun _ -> async { return Ok value })

    /// A saga that does nothing.
    member _.Zero(): SagaComputation<unit, 'e> =
        SagaComputation(fun _ -> async { return Ok () })

    /// Runs 'computation' as it is.
    member _.ReturnFrom(computation: SagaComputation<'a, 'e>): SagaComputation<'a, 'e> =
        computation

    /// Runs 'computation' and continues with 'binder' when it succeeds.
    /// An Error ends the saga and is passed on untouched.
    member _.Bind(computation: SagaComputation<'a, 'e>, binder: 'a -> SagaComputation<'b, 'e>): SagaComputation<'b, 'e> =
        SagaComputation(fun trail ->
            async {
                let! result = computation.Run trail
                match result with
                | Ok value -> return! (binder value).Run trail
                | Error error -> return Error error
            })

    /// Runs 'first' and then 'second'.
    member _.Combine(first: SagaComputation<unit, 'e>, second: SagaComputation<'a, 'e>): SagaComputation<'a, 'e> =
        SagaComputation(fun trail ->
            async {
                do! first.Run trail
                return! second.Run trail
            })

    /// Builds the saga when it is run, so nothing happens before that.
    member _.Delay(create: unit -> SagaComputation<'a, 'e>): SagaComputation<'a, 'e> =
        SagaComputation(fun trail -> (create ()).Run trail)

    /// Runs 'body'. When the code inside the try throws, the steps completed
    /// inside the try are undone before the handler runs and the steps before
    /// the try stay. Errors are not caught.
    member _.TryWith(body: SagaComputation<'a, 'e>, handler: exn -> SagaComputation<'a, 'e>): SagaComputation<'a, 'e> =
        SagaComputation(fun trail ->
            let mark = trail.Count
            async {
                try
                    return! body.Run trail
                with error ->
                    do! trail.UndoTo mark
                    return! failWith error
            })

/// One step of a saga: an action that can be taken back.
///
/// 'undo' receives the value of the action. It is only called when the step has
/// to be undone, never before, and never for a step that failed.
let step (action: Async<Result<'a, 'e>>) (undo: 'a -> Async<unit>): SagaComputation<'a, 'e> =
    SagaComputation(fun trail ->
        async {
            let! result = action
            match result with
            | Ok value -> return Ok (trail.Push(undo value); value)
            | Error error -> return Error error
        })

/// The computation expression for sagas.
let saga = SagaBuilder()

/// Runs sagas.
module Saga =

    /// Runs 'computation'.
    ///
    /// Building a saga and calling 'run' does nothing, not even the code before
    /// the first step. Everything happens when the returned Async is started, and
    /// again from the beginning with every start, so starts may overlap. When the
    /// run ends with an Error or throws, all completed steps are undone first,
    /// the last one first; the caller then gets the Error or the original
    /// exception object.
    let run (computation: SagaComputation<'a, 'e>): Async<Result<'a, 'e>> =
        async {
            let trail = Trail()
            let! result =
                async {
                    try
                        return! computation.Run trail
                    with error ->
                        do! trail.UndoTo 0
                        return! failWith error
                }
            match result with
            | Ok _ -> return result
            | Error _ ->
                do! trail.UndoTo 0
                return result
        }
