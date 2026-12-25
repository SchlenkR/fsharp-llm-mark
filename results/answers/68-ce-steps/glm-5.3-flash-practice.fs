module Solution

/// One step of a saga: an action to run, and how to undo what it did.
type Step<'a, 'e> =
    | Step of Async<Result<'a, 'e>> * ('a -> Async<unit>)

/// The undos of the steps completed in one run of a saga, in the order of completion.
type UndoStack = ResizeArray<unit -> Async<unit>>

/// Work in several steps that can be taken back. Run it with Saga.run.
type Saga<'a, 'e> =
    | SagaFn of (UndoStack -> Async<Result<'a, 'e>>)

/// Runs a saga against one undo stack.
let runWith (stack: UndoStack) (SagaFn body) : Async<Result<'a, 'e>> = body stack

/// Runs one step. Its undo is noted when the action has succeeded.
/// The undo itself is called only when it is the turn of its step.
let runStep (stack: UndoStack) (Step (action, undo)) : Async<Result<'a, 'e>> =
    async {
        let! result = action
        match result with
        | Ok v ->
            stack.Add(fun () -> undo v)
            return Ok v
        | Error e -> return Error e
    }

/// Undoes every step completed after the mark, the last one first.
/// The next undo starts only when the Async of the one before has finished.
let undoTo (stack: UndoStack) (mark: int) : Async<unit> =
    async {
        let mutable i = stack.Count - 1
        while i >= mark do
            let undo = stack[i]
            stack.RemoveAt i
            do! undo ()
            i <- i - 1
    }

/// Undoes every completed step of a run, the last one first.
let undoAll (stack: UndoStack) : Async<unit> = undoTo stack 0

/// The builder behind the saga computation expression.
type SagaBuilder() =

    member _.Return(value: 'a) : Saga<'a, 'e> =
        SagaFn(fun _ -> async { return Ok value })

    member _.Zero() : Saga<unit, 'e> =
        SagaFn(fun _ -> async { return Ok () })

    member _.Delay(body: unit -> Saga<'a, 'e>) : Saga<'a, 'e> =
        SagaFn(fun stack -> runWith stack (body ()))

    member _.Combine(first: Saga<'u, 'e>, rest: Saga<'b, 'e>) : Saga<'b, 'e> =
        SagaFn(fun stack ->
            async {
                let! r = runWith stack first
                match r with
                | Ok _ -> return! runWith stack rest
                | Error e -> return Error e
            })

    member _.Bind(step: Step<'a, 'e>, next: 'a -> Saga<'b, 'e>) : Saga<'b, 'e> =
        SagaFn(fun stack ->
            async {
                let! r = runStep stack step
                match r with
                | Ok v -> return! runWith stack (next v)
                | Error e -> return Error e
            })

    member _.Bind(saga: Saga<'a, 'e>, next: 'a -> Saga<'b, 'e>) : Saga<'b, 'e> =
        SagaFn(fun stack ->
            async {
                let! r = runWith stack saga
                match r with
                | Ok v -> return! runWith stack (next v)
                | Error e -> return Error e
            })

    member _.ReturnFrom(saga: Saga<'a, 'e>) : Saga<'a, 'e> = saga

    member _.ReturnFrom(step: Step<'a, 'e>) : Saga<'a, 'e> =
        SagaFn(fun stack -> runStep stack step)

    /// Catches every exception from inside the body, but no Errors.
    /// Before the handler runs, the steps completed inside are undone.
    member _.TryWith(body: Saga<'a, 'e>, handler: exn -> Saga<'a, 'e>) : Saga<'a, 'e> =
        SagaFn(fun stack ->
            async {
                let mark = stack.Count
                try
                    return! runWith stack body
                with ex ->
                    do! undoTo stack mark
                    return! runWith stack (handler ex)
            })

    /// Reads the next element only after the round before it has succeeded,
    /// and always disposes the enumerator.
    member _.For(items: seq<'a>, body: 'a -> Saga<unit, 'e>) : Saga<unit, 'e> =
        SagaFn(fun stack ->
            async {
                let enumerator = items.GetEnumerator()
                try
                    let mutable goOn = true
                    let mutable result: Result<unit, 'e> = Ok ()
                    while goOn do
                        if enumerator.MoveNext() then
                            let! r = runWith stack (body enumerator.Current)
                            match r with
                            | Ok () -> ()
                            | Error e ->
                                result <- Error e
                                goOn <- false
                        else
                            goOn <- false
                    return result
                finally
                    enumerator.Dispose()
            })

/// Builds a saga.
let saga = SagaBuilder()

/// Creates a step from an action and the way to take it back.
let step (action: Async<Result<'a, 'e>>) (undo: 'a -> Async<unit>) : Step<'a, 'e> =
    Step(action, undo)

[<CompilationRepresentation(CompilationRepresentationFlags.ModuleSuffix)>]
module Saga =

    /// Runs the saga. Nothing happens before the returned Async is started,
    /// and every start runs the whole saga again from the beginning.
    /// The first Error ends the saga: the completed steps are undone, the
    /// last one first, before the result comes back. An exception undoes the
    /// completed steps too, and the caller gets the original exception object.
    let run (work: Saga<'a, 'e>) : Async<Result<'a, 'e>> =
        async {
            let stack = ResizeArray<unit -> Async<unit>>()
            try
                let! result = runWith stack work
                match result with
                | Ok _ -> return result
                | Error _ ->
                    do! undoAll stack
                    return result
            with ex ->
                do! undoAll stack
                return! raise ex
        }
