module Solution

open System
open System.Collections.Generic

type Saga<'a, 'e> = Saga of (ResizeArray<unit -> Async<unit>> -> Async<Result<'a, 'e>>)

module Saga =
    let internal runWithStack (stack: ResizeArray<unit -> Async<unit>>) (Saga f) = f stack

    let internal undoTo (stack: ResizeArray<unit -> Async<unit>>) (mark: int) = async {
        while stack.Count > mark do
            let i = stack.Count - 1
            let undo = stack.[i]
            stack.RemoveAt(i)
            do! undo ()
    }

    let run (Saga f) = async {
        let stack = ResizeArray<unit -> Async<unit>>()
        try
            let! res = f stack
            match res with
            | Ok v -> return Ok v
            | Error e ->
                do! undoTo stack 0
                return Error e
        with ex ->
            do! undoTo stack 0
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex).Throw()
            return Unchecked.defaultof<Result<'a, 'e>>
    }

type SagaBuilder() =
    member _.Return(value: 'a) : Saga<'a, 'e> =
        Saga(fun _ -> async { return Ok value })

    member _.ReturnFrom(saga: Saga<'a, 'e>) : Saga<'a, 'e> = saga

    member _.Zero() : Saga<unit, 'e> =
        Saga(fun _ -> async { return Ok () })

    member _.Delay(body: unit -> Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun stack -> async { return! Saga.runWithStack stack (body ()) })

    member _.Bind(saga: Saga<'a, 'e>, next: 'a -> Saga<'b, 'e>) : Saga<'b, 'e> =
        Saga(fun stack -> async {
            let! res = Saga.runWithStack stack saga
            match res with
            | Ok v -> return! Saga.runWithStack stack (next v)
            | Error e -> return Error e
        })

    member _.Combine(first: Saga<unit, 'e>, rest: Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun stack -> async {
            let! res = Saga.runWithStack stack first
            match res with
            | Ok () -> return! Saga.runWithStack stack rest
            | Error e -> return Error e
        })

    member _.For(items: seq<'a>, body: 'a -> Saga<unit, 'e>) : Saga<unit, 'e> =
        Saga(fun stack -> async {
            use e = items.GetEnumerator()
            let mutable stop = false
            let mutable error = None
            while not stop && e.MoveNext() do
                let! res = Saga.runWithStack stack (body e.Current)
                match res with
                | Ok () -> ()
                | Error err ->
                    error <- Some err
                    stop <- true
            match error with
            | Some err -> return Error err
            | None -> return Ok ()
        })

    member _.While(condition: unit -> bool, body: Saga<unit, 'e>) : Saga<unit, 'e> =
        Saga(fun stack -> async {
            let mutable stop = false
            let mutable error = None
            while not stop && condition () do
                let! res = Saga.runWithStack stack body
                match res with
                | Ok () -> ()
                | Error err ->
                    error <- Some err
                    stop <- true
            match error with
            | Some err -> return Error err
            | None -> return Ok ()
        })

    member _.TryWith(body: Saga<'a, 'e>, handler: exn -> Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun stack -> async {
            let mark = stack.Count
            try
                return! Saga.runWithStack stack body
            with ex ->
                do! Saga.undoTo stack mark
                return! Saga.runWithStack stack (handler ex)
        })

let saga = SagaBuilder()

let step (action: Async<Result<'a, 'e>>) (undo: 'a -> Async<unit>) : Saga<'a, 'e> =
    Saga(fun stack -> async {
        let! res = action
        match res with
        | Ok v ->
            stack.Add(fun () -> undo v)
            return Ok v
        | Error e -> return Error e
    })
