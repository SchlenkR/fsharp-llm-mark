module Solution

open System

/// One completed step on the undo stack. Each node keeps the previous one,
/// so a scope can be unwound back to a mark captured before it started.
type UndoNode =
    { Thunk: unit -> Async<unit>
      Prev: UndoNode option }

/// The undo stack shared by every step of one run. A fresh instance is created
/// for each start, so starts never interfere with each other.
type Undo() =
    let mutable top: UndoNode option = None

    member _.Push(thunk: unit -> Async<unit>) =
        top <- Some { Thunk = thunk; Prev = top }

    /// Captures the current top so a scope can be unwound back to it later.
    member _.Mark() : UndoNode option = top

    /// Calls the undo thunks from the top down to (but not including) `mark`,
    /// one after another, waiting for each before starting the next. A loop is
    /// used instead of recursion so that unwinding a very large number of steps
    /// cannot overflow the stack.
    member _.UnwindTo(mark: UndoNode option) : Async<unit> =
        async {
            let mutable continueUnwinding = true
            while continueUnwinding do
                match top with
                | Some node ->
                    let stop =
                        match mark with
                        | None -> false
                        | Some m -> obj.ReferenceEquals(node, m)
                    if stop then
                        continueUnwinding <- false
                    else
                        let thunk = node.Thunk
                        top <- node.Prev
                        do! thunk ()
                | None ->
                    continueUnwinding <- false
        }

    member this.UnwindAll() : Async<unit> = this.UnwindTo None

/// A saga is a description of work. Nothing runs until it is given an undo
/// stack and started. Building a saga only builds these descriptions.
type Saga<'a, 'e> = Saga of (Undo -> Async<Result<'a, 'e>>)

type SagaBuilder() =
    member _.Return(value: 'a) : Saga<'a, 'e> =
        Saga(fun _ -> async { return Ok value })

    member _.ReturnFrom(saga: Saga<'a, 'e>) : Saga<'a, 'e> = saga

    member _.ReturnFromFinal(saga: Saga<'a, 'e>) : Saga<'a, 'e> = saga

    member _.Zero() : Saga<unit, 'e> =
        Saga(fun _ -> async { return Ok () })

    member _.Delay(body: unit -> Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun undo ->
            let (Saga work) = body ()
            work undo)

    member _.Bind(saga: Saga<'a, 'e>, next: 'a -> Saga<'b, 'e>) : Saga<'b, 'e> =
        Saga(fun undo ->
            async {
                let (Saga work) = saga
                match! work undo with
                | Ok value ->
                    let (Saga rest) = next value
                    match! rest undo with
                    | Ok result -> return Ok result
                    | Error error ->
                        do! undo.UnwindAll ()
                        return Error error
                | Error error ->
                    do! undo.UnwindAll ()
                    return Error error
            })

    member _.Combine(first: Saga<unit, 'e>, rest: Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun undo ->
            async {
                let (Saga work) = first
                let! result = work undo
                match result with
                | Ok () ->
                    let (Saga tail) = rest
                    return! tail undo
                | Error error ->
                    return Error error
            })

    member _.For(items: seq<'a>, body: 'a -> Saga<unit, 'e>) : Saga<unit, 'e> =
        Saga(fun undo ->
            async {
                use enumerator = items.GetEnumerator ()
                let mutable failed = false
                let mutable failure = Unchecked.defaultof<'e>
                while not failed && enumerator.MoveNext () do
                    let item = enumerator.Current
                    let (Saga work) = body item
                    let! result = work undo
                    match result with
                    | Ok () -> ()
                    | Error error ->
                        do! undo.UnwindAll ()
                        failure <- error
                        failed <- true
                if failed then
                    return Error failure
                else
                    return Ok ()
            })

    member _.TryWith(body: Saga<'a, 'e>, handler: exn -> Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun undo ->
            async {
                let mark = undo.Mark ()
                try
                    let (Saga work) = body
                    match! work undo with
                    | Ok value -> return Ok value
                    | Error error -> return Error error
                with exn ->
                    do! undo.UnwindTo mark
                    let (Saga handled) = handler exn
                    return! handled undo
            })

let saga = SagaBuilder ()

module Saga =
    /// Runs a saga. Each start builds a fresh undo stack and runs from the
    /// beginning. If an action or the block throws and no handler catches it,
    /// every completed step is undone and the original exception is rethrown.
    let run (Saga work) : Async<Result<'a, 'e>> =
        async {
            let undo = Undo ()
            try
                let! result = work undo
                match result with
                | Ok value -> return Ok value
                | Error error ->
                    do! undo.UnwindAll ()
                    return Error error
            with exn ->
                do! undo.UnwindAll ()
                return raise exn
        }

/// A single step: an action whose result can be undone. The undo function is
/// only called when the step's turn to be undone comes, never earlier.
let step (action: Async<Result<'a, 'e>>) (undo: 'a -> Async<unit>) : Saga<'a, 'e> =
    Saga(fun undoStack ->
        async {
            match! action with
            | Ok value ->
                undoStack.Push(fun () -> undo value)
                return Ok value
            | Error error ->
                return Error error
        })
