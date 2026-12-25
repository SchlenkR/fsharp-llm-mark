module Solution

open System
open System.Collections.Generic

/// The state belonging to one start of a saga.  In particular, this is not
/// stored on the builder or on a Saga value: concurrent starts must not share
/// their compensation stacks.
type internal SagaRuntime =
    { Undos: ResizeArray<unit -> Async<unit>> }

/// A saga is a description of work.  The function is only invoked by an Async
/// which has been started.
type Saga<'a, 'e> = internal Saga of (SagaRuntime -> Async<Result<'a, 'e>>)

let internal execute (Saga computation) runtime = computation runtime

let internal undoTo (runtime: SagaRuntime) count =
    async {
        while runtime.Undos.Count > count do
            let index = runtime.Undos.Count - 1
            let undo = runtime.Undos[index]
            runtime.Undos.RemoveAt(index)
            do! undo ()
    }

module Saga =
    /// Start a fresh execution of a saga.  No part of the computation is run
    /// while this function is being called.
    let run (Saga computation) =
        async {
            let runtime = { Undos = ResizeArray() }
            try
                let! result = computation runtime
                match result with
                | Ok value -> return Ok value
                | Error error ->
                    do! undoTo runtime 0
                    return Error error
            with error ->
                do! undoTo runtime 0
                return raise error
        }

/// Make one compensatable step.  The undo function is deliberately stored,
/// rather than applied, until compensation actually reaches this step.
let step (action: Async<Result<'a, 'e>>) (undo: 'a -> Async<unit>) : Saga<'a, 'e> =
    Saga(fun runtime ->
        async {
            let! result = action
            match result with
            | Error error -> return Error error
            | Ok value ->
                runtime.Undos.Add(fun () -> undo value)
                return Ok value
        })

type SagaBuilder() =
    member _.Return(value: 'a) : Saga<'a, 'e> =
        Saga(fun _ -> async.Return(Ok value))

    member _.ReturnFrom(source: Saga<'a, 'e>) : Saga<'a, 'e> = source

    member _.Bind(source: Saga<'a, 'e>, next: 'a -> Saga<'b, 'e>) : Saga<'b, 'e> =
        Saga(fun runtime ->
            async {
                let! result = execute source runtime
                match result with
                | Error error -> return Error error
                | Ok value ->
                    let following = next value
                    return! execute following runtime
            })

    member _.Zero() : Saga<unit, 'e> =
        Saga(fun _ -> async.Return(Ok ()))

    member _.Combine(first: Saga<unit, 'e>, rest: Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun runtime ->
            async {
                let! result = execute first runtime
                match result with
                | Error error -> return Error error
                | Ok () -> return! execute rest runtime
            })

    member _.Delay(body: unit -> Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun runtime ->
            async {
                let computation = body ()
                return! execute computation runtime
            })

    member _.Run(source: Saga<'a, 'e>) : Saga<'a, 'e> = source

    member _.TryWith(body: Saga<'a, 'e>, handler: exn -> Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun runtime ->
            async {
                let mark = runtime.Undos.Count
                try
                    let! result = execute body runtime
                    return result
                with error ->
                    do! undoTo runtime mark
                    return! execute (handler error) runtime
            })

    member _.For(items: seq<'a>, body: 'a -> Saga<unit, 'e>) : Saga<unit, 'e> =
        Saga(fun runtime ->
            async {
                let enumerator = items.GetEnumerator()
                try
                    let mutable finished = false
                    let mutable outcome = Ok ()
                    while not finished do
                        if enumerator.MoveNext() then
                            let! round = execute (body (enumerator.Current)) runtime
                            match round with
                            | Ok () -> ()
                            | Error error ->
                                outcome <- Error error
                                finished <- true
                        else
                            finished <- true
                    return outcome
                finally
                    enumerator.Dispose()
            })

let saga = SagaBuilder()
