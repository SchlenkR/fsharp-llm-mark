module Solution

open System

/// A saga is a description of work that, when run against an undo stack,
/// performs steps and records how to undo each completed one.
/// Nothing runs until the stack is supplied and the work is started.
type Saga<'a, 'e> = Saga of (ResizeArray<unit -> Async<unit>> -> Async<Result<'a, 'e>>)

type SagaBuilder() =
    member _.Return(value: 'a) : Saga<'a, 'e> =
        Saga(fun _ -> async { return Ok value })

    member _.ReturnFrom(saga: Saga<'a, 'e>) : Saga<'a, 'e> = saga

    member _.Zero() : Saga<unit, 'e> =
        Saga(fun _ -> async { return Ok () })

    member _.Bind(saga: Saga<'a, 'e>, next: 'a -> Saga<'b, 'e>) : Saga<'b, 'e> =
        Saga(fun stack -> async {
            let (Saga work) = saga
            let! result = work stack
            match result with
            | Error error -> return Error error
            | Ok value ->
                let (Saga rest) = next value
                return! rest stack
        })

    member _.Combine(first: Saga<unit, 'e>, rest: Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun stack -> async {
            let (Saga work) = first
            let! result = work stack
            match result with
            | Error error -> return Error error
            | Ok _ ->
                let (Saga tail) = rest
                return! tail stack
        })

    member _.Delay(body: unit -> Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun stack ->
            let (Saga work) = body ()
            work stack)

    member _.For(items: seq<'t>, body: 't -> Saga<unit, 'e>) : Saga<unit, 'e> =
        Saga(fun stack -> async {
            use enumerator = items.GetEnumerator()
            let mutable outcome : Result<unit, 'e> = Ok ()
            let mutable running = true
            while running && enumerator.MoveNext() do
                let (Saga work) = body enumerator.Current
                let! result = work stack
                match result with
                | Error error ->
                    outcome <- Error error
                    running <- false
                | Ok _ -> ()
            return outcome
        })

    member _.While(condition: unit -> bool, body: Saga<unit, 'e>) : Saga<unit, 'e> =
        Saga(fun stack -> async {
            let (Saga work) = body
            let mutable outcome : Result<unit, 'e> = Ok ()
            let mutable running = true
            while running && condition () do
                let! result = work stack
                match result with
                | Error error ->
                    outcome <- Error error
                    running <- false
                | Ok _ -> ()
            return outcome
        })

    member _.TryWith(body: Saga<'a, 'e>, handler: exn -> Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun stack -> async {
            let mark = stack.Count
            let (Saga work) = body
            try
                let! result = work stack
                return result
            with exn ->
                // Undo only the steps completed inside the try, last first.
                while stack.Count > mark do
                    let undo = stack.[stack.Count - 1]
                    stack.RemoveAt(stack.Count - 1)
                    do! undo ()
                let (Saga handled) = handler exn
                return! handled stack
        })

let saga = SagaBuilder()

/// A step: an action whose result may be undone by calling `undo` with the value.
let step (action: Async<Result<'a, 'e>>) (undo: 'a -> Async<unit>) : Saga<'a, 'e> =
    Saga(fun stack -> async {
        let! result = action
        match result with
        | Ok value ->
            stack.Add(fun () -> undo value)
            return Ok value
        | Error error -> return Error error
    })

module Saga =
    let private unwind (stack: ResizeArray<unit -> Async<unit>>) =
        async {
            while stack.Count > 0 do
                let undo = stack.[stack.Count - 1]
                stack.RemoveAt(stack.Count - 1)
                do! undo ()
        }

    let run (Saga work) : Async<Result<'a, 'e>> =
        async {
            let stack = ResizeArray<unit -> Async<unit>> ()
            let! outcome = Async.Catch (work stack)
            match outcome with
            | Choice1Of2 (Ok value) -> return Ok value
            | Choice1Of2 (Error error) ->
                do! unwind stack
                return Error error
            | Choice2Of2 exn ->
                do! unwind stack
                return raise exn
        }
