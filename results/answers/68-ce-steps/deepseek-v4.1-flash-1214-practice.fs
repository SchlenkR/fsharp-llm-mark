module Solution

open System

type private SagaState =
    { Undos: ResizeArray<unit -> Async<unit>> }

type Saga<'a, 'e> = private Saga of (SagaState -> Async<Result<'a, 'e>>)

module private SagaInternal =
    let unwindTo (state: SagaState) (mark: int) : Async<unit> =
        async {
            while state.Undos.Count > mark do
                let index = state.Undos.Count - 1
                let undo = state.Undos.[index]
                state.Undos.RemoveAt(index)
                do! undo ()
        }

    let runSaga (state: SagaState) (Saga saga) = saga state

type SagaBuilder() =
    member _.Return(value: 'a) : Saga<'a, 'e> =
        Saga(fun _ -> async { return Ok value })

    member _.ReturnFrom(saga: Saga<'a, 'e>) : Saga<'a, 'e> = saga

    member _.Zero() : Saga<unit, 'e> =
        Saga(fun _ -> async { return Ok () })

    member _.Bind(saga: Saga<'a, 'e>, next: 'a -> Saga<'b, 'e>) : Saga<'b, 'e> =
        Saga(fun state ->
            async {
                match! SagaInternal.runSaga state saga with
                | Ok value -> return! SagaInternal.runSaga state (next value)
                | Error e -> return Error e
            })

    member _.Combine(first: Saga<unit, 'e>, rest: Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun state ->
            async {
                match! SagaInternal.runSaga state first with
                | Ok () -> return! SagaInternal.runSaga state rest
                | Error e -> return Error e
            })

    member _.Delay(body: unit -> Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun state -> async { return! SagaInternal.runSaga state (body ()) })

    member _.For(items: seq<'a>, body: 'a -> Saga<unit, 'e>) : Saga<unit, 'e> =
        Saga(fun state ->
            async {
                use enumerator = items.GetEnumerator()
                let mutable result = Ok ()
                let mutable continueLoop = true
                while continueLoop && enumerator.MoveNext() do
                    match! SagaInternal.runSaga state (body enumerator.Current) with
                    | Ok () -> ()
                    | Error e ->
                        result <- Error e
                        continueLoop <- false
                return result
            })

    member _.TryWith(body: Saga<'a, 'e>, handler: exn -> Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun state ->
            async {
                let mark = state.Undos.Count
                try
                    return! SagaInternal.runSaga state body
                with exn ->
                    do! SagaInternal.unwindTo state mark
                    return! SagaInternal.runSaga state (handler exn)
            })

let saga = SagaBuilder()

let step (action: Async<Result<'a, 'e>>) (undo: 'a -> Async<unit>) : Saga<'a, 'e> =
    Saga(fun state ->
        async {
            match! action with
            | Ok value ->
                state.Undos.Add(fun () -> undo value)
                return Ok value
            | Error e -> return Error e
        })

module Saga =
    let run (Saga saga: Saga<'a, 'e>) : Async<Result<'a, 'e>> =
        async {
            let state = { Undos = ResizeArray() }
            try
                match! saga state with
                | Ok value -> return Ok value
                | Error e ->
                    do! SagaInternal.unwindTo state 0
                    return Error e
            with exn ->
                do! SagaInternal.unwindTo state 0
                return raise exn
        }
