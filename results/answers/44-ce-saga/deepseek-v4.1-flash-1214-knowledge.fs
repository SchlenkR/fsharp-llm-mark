module Solution

open System
open System.Runtime.ExceptionServices

/// A saga is a computation that records undo actions while it runs.
/// The argument is the shared undo stack of the enclosing saga run.
type Saga<'a, 'e> =
    | SagaOf of (ResizeArray<Async<unit>> -> Async<Result<'a, 'e>>)

let private invoke (saga: Saga<'a, 'e>) (stack: ResizeArray<Async<unit>>) : Async<Result<'a, 'e>> =
    match saga with
    | SagaOf f -> f stack

/// Runs the undo actions from the top of the stack down to (but excluding) mark,
/// then removes those entries from the stack.
let private unwind (stack: ResizeArray<Async<unit>>) (mark: int) : Async<unit> =
    async {
        let mutable i = stack.Count - 1
        while i >= mark do
            do! stack.[i]
            i <- i - 1
        if stack.Count > mark then
            stack.RemoveRange(mark, stack.Count - mark)
    }

/// A single step: runs the action and registers the undo for its value on success.
let step (action: Async<Result<'a, 'e>>) (undo: 'a -> Async<unit>) : Saga<'a, 'e> =
    SagaOf (fun stack ->
        async {
            let! result = action
            match result with
            | Ok value ->
                stack.Add(undo value)
                return Ok value
            | Error error -> return Error error
        })

let private bind (saga: Saga<'a, 'e>) (continuation: 'a -> Saga<'b, 'e>) : Saga<'b, 'e> =
    SagaOf (fun stack ->
        async {
            let! result = invoke saga stack
            match result with
            | Ok value -> return! invoke (continuation value) stack
            | Error error -> return Error error
        })

module Saga =

    let run (saga: Saga<'a, 'e>) : Async<Result<'a, 'e>> =
        async {
            let stack = ResizeArray<Async<unit>>()
            let! outcome =
                async {
                    try
                        let! result = invoke saga stack
                        return Choice1Of2 result
                    with ex ->
                        return Choice2Of2 ex
                }
            match outcome with
            | Choice1Of2 (Ok value) -> return Ok value
            | Choice1Of2 (Error error) ->
                do! unwind stack 0
                return Error error
            | Choice2Of2 ex ->
                do! unwind stack 0
                ExceptionDispatchInfo.Capture(ex).Throw()
                return Unchecked.defaultof<Result<'a, 'e>>
        }

type SagaBuilder() =

    member _.Return(value: 'a) : Saga<'a, 'e> =
        SagaOf (fun _ -> async { return Ok value })

    member _.ReturnFrom(saga: Saga<'a, 'e>) : Saga<'a, 'e> = saga

    member _.Bind(saga: Saga<'a, 'e>, continuation: 'a -> Saga<'b, 'e>) : Saga<'b, 'e> =
        bind saga continuation

    member _.Zero() : Saga<unit, 'e> =
        SagaOf (fun _ -> async { return Ok () })

    member _.Delay(body: unit -> Saga<'a, 'e>) : Saga<'a, 'e> =
        SagaOf (fun stack ->
            async {
                let! result = invoke (body ()) stack
                return result
            })

    member _.Run(saga: Saga<'a, 'e>) : Saga<'a, 'e> = saga

    member _.Combine(first: Saga<unit, 'e>, second: Saga<'a, 'e>) : Saga<'a, 'e> =
        bind first (fun () -> second)

    member _.IfThen(guard: bool, body: Saga<unit, 'e>) : Saga<unit, 'e> =
        if guard then body
        else SagaOf (fun _ -> async { return Ok () })

    member _.IfThenElse(guard: bool, whenTrue: Saga<'a, 'e>, whenFalse: Saga<'a, 'e>) : Saga<'a, 'e> =
        if guard then whenTrue else whenFalse

    member _.For(items: seq<'a>, body: 'a -> Saga<unit, 'e>) : Saga<unit, 'e> =
        SagaOf (fun stack ->
            async {
                let mutable error : 'e option = None
                use enumerator = items.GetEnumerator()
                while error.IsNone && enumerator.MoveNext() do
                    let! result = invoke (body enumerator.Current) stack
                    match result with
                    | Ok () -> ()
                    | Error er -> error <- Some er
                match error with
                | Some er -> return Error er
                | None -> return Ok ()
            })

    member _.While(guard: unit -> bool, body: Saga<unit, 'e>) : Saga<unit, 'e> =
        SagaOf (fun stack ->
            async {
                let mutable error : 'e option = None
                while error.IsNone && guard() do
                    let! result = invoke body stack
                    match result with
                    | Ok () -> ()
                    | Error er -> error <- Some er
                match error with
                | Some er -> return Error er
                | None -> return Ok ()
            })

    member _.TryWith(body: Saga<'a, 'e>, handler: exn -> Saga<'a, 'e>) : Saga<'a, 'e> =
        SagaOf (fun stack ->
            async {
                let mark = stack.Count
                try
                    let! result = invoke body stack
                    return result
                with ex ->
                    do! unwind stack mark
                    let! result = invoke (handler ex) stack
                    return result
            })

let saga = SagaBuilder()
