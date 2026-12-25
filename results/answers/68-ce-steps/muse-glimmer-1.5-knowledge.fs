module Solution

open System
open System.Collections.Generic

type UndoContext =
    { mutable Stack: (unit -> Async<unit>) list }

type Saga<'a, 'e> (execute: UndoContext -> Async<Result<'a, 'e>>) =
    member _.Execute = execute

let undoUntil (ctx: UndoContext) (snapshot: (unit -> Async<unit>) list) : Async<unit> =
    async {
        while not (Object.ReferenceEquals(ctx.Stack, snapshot)) do
            match ctx.Stack with
            | [] -> ctx.Stack <- snapshot
            | thunk :: rest ->
                ctx.Stack <- rest
                do! thunk()
    }

type SagaBuilder() =
    member _.Return<'a, 'e> (value: 'a) : Saga<'a, 'e> =
        Saga(fun _ -> async.Return (Ok value))

    member _.Bind<'a, 'b, 'e> (saga: Saga<'a, 'e>) (f: 'a -> Saga<'b, 'e>) : Saga<'b, 'e> =
        Saga(fun ctx ->
            async {
                let! result = saga.Execute ctx
                match result with
                | Ok a -> return! (f a).Execute ctx
                | Error e -> return Error e
            })

    member _.Delay<'a, 'e> (f: unit -> Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun ctx ->
            async {
                let saga = f()
                return! saga.Execute ctx
            })

    member _.ReturnFrom<'a, 'e> (saga: Saga<'a, 'e>) : Saga<'a, 'e> = saga

    member _.Zero<'e>() : Saga<unit, 'e> =
        Saga(fun _ -> async.Return (Ok ()))

    member _.Combine<'a, 'e> (first: Saga<'a, 'e>) (second: Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun ctx ->
            async {
                let! result = first.Execute ctx
                match result with
                | Ok _ -> return! second.Execute ctx
                | Error e -> return Error e
            })

    member _.For<'seq, 'T, 'a, 'e> (sequence: 'seq) (body: 'T -> Saga<'a, 'e>) : Saga<unit, 'e> when 'seq :> IEnumerable<'T> =
        Saga(fun ctx ->
            async {
                use enumerator = sequence.GetEnumerator()
                while enumerator.MoveNext() do
                    let! result = (body enumerator.Current).Execute ctx
                    match result with
                    | Ok _ -> ()
                    | Error e -> return Error e
                return Ok ()
            })

    member _.TryWith<'a, 'e> (saga: Saga<'a, 'e>) (handler: exn -> Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun ctx ->
            async {
                let snapshot = ctx.Stack
                try
                    let! result = saga.Execute ctx
                    return result
                with ex ->
                    do! undoUntil ctx snapshot
                    return! (handler ex).Execute ctx
            })

let saga = SagaBuilder()

let step<'a, 'e> (action: Async<Result<'a, 'e>>) (undo: 'a -> Async<unit>) : Saga<'a, 'e> =
    Saga(fun ctx ->
        async {
            let! result = action
            match result with
            | Ok a ->
                ctx.Stack <- (fun () -> undo a) :: ctx.Stack
                return Ok a
            | Error e -> return Error e
        })

module Saga =
    let run<'a, 'e> (saga: Saga<'a, 'e>) : Async<Result<'a, 'e>> =
        async {
            let ctx = { Stack = [] }
            try
                let! result = saga.Execute ctx
                match result with
                | Ok _ -> return result
                | Error _ ->
                    do! undoUntil ctx []
                    return result
            with ex ->
                do! undoUntil ctx []
                raise ex
        }
