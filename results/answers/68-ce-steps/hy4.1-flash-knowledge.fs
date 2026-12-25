module Solution

open System.Collections.Generic
open System.Runtime.ExceptionServices

type Step<'a, 'e> =
    Step of Async<Result<'a, 'e>> * ('a -> Async<unit>)

let step (action: Async<Result<'a, 'e>>) (undo: 'a -> Async<unit>) : Step<'a, 'e> =
    Step(action, undo)

type SagaRuntime() =
    let undos = Stack<unit -> Async<unit>>()

    member internal _.Count = undos.Count

    member internal _.Push (undo: unit -> Async<unit>) =
        undos.Push undo

    member internal _.CompensateTo (mark: int) : Async<unit> =
        async {
            while undos.Count > mark do
                let undo = undos.Pop()
                do! undo ()
        }

type SagaComputation<'a, 'e> =
    SagaCase of (SagaRuntime -> Async<Result<'a, 'e>>)

let private execute (SagaCase f) (rt: SagaRuntime) : Async<Result<'a, 'e>> =
    f rt

let private stepToSaga (Step(action, undo)) : SagaComputation<'a, 'e> =
    SagaCase(fun rt ->
        async {
            let! result = action
            match result with
            | Ok value ->
                rt.Push(fun () -> undo value)
                return Ok value
            | Error error ->
                return Error error
        })

let private delaySaga (f: unit -> SagaComputation<'a, 'e>) : SagaComputation<'a, 'e> =
    SagaCase(fun rt ->
        let computation = f ()
        execute computation rt)

let private returnSaga (value: 'a) : SagaComputation<'a, 'e> =
    SagaCase(fun _ -> async.Return(Ok value))

let private zeroSaga () : SagaComputation<unit, 'e> =
    SagaCase(fun _ -> async.Return(Ok ()))

let private bindSaga
    (computation: SagaComputation<'a, 'e>)
    (f: 'a -> SagaComputation<'b, 'e>)
    : SagaComputation<'b, 'e> =
    SagaCase(fun rt ->
        async {
            let! result = execute computation rt
            match result with
            | Ok value -> return! execute (f value) rt
            | Error error -> return Error error
        })

let private bindStep
    (s: Step<'a, 'e>)
    (f: 'a -> SagaComputation<'b, 'e>)
    : SagaComputation<'b, 'e> =
    bindSaga (stepToSaga s) f

let private combineSaga
    (first: SagaComputation<'a, 'e>)
    (second: SagaComputation<'b, 'e>)
    : SagaComputation<'b, 'e> =
    bindSaga first (fun _ -> second)

let private combineStep
    (first: Step<'a, 'e>)
    (second: SagaComputation<'b, 'e>)
    : SagaComputation<'b, 'e> =
    bindStep first (fun _ -> second)

let private forSaga
    (source: seq<'a>)
    (body: 'a -> SagaComputation<'b, 'e>)
    : SagaComputation<unit, 'e> =
    SagaCase(fun rt ->
        async {
            use enumerator = source.GetEnumerator()
            let mutable finished = false
            let mutable error : 'e option = None

            while not finished do
                if enumerator.MoveNext() then
                    let! result = execute (body (enumerator.Current)) rt
                    match result with
                    | Ok _ -> ()
                    | Error err ->
                        error <- Some err
                        finished <- true
                else
                    finished <- true

            match error with
            | Some err -> return Error err
            | None -> return Ok ()
        })

let private tryWithSaga
    (body: SagaComputation<'a, 'e>)
    (handler: exn -> SagaComputation<'a, 'e>)
    : SagaComputation<'a, 'e> =
    SagaCase(fun rt ->
        async {
            let mark = rt.Count
            try
                return! execute body rt
            with ex ->
                do! rt.CompensateTo mark
                return! execute (handler ex) rt
        })

module Saga =
    let run (computation: SagaComputation<'a, 'e>) : Async<Result<'a, 'e>> =
        async {
            let rt = SagaRuntime()
            try
                let! result = execute computation rt
                match result with
                | Ok _ -> return result
                | Error _ ->
                    do! rt.CompensateTo 0
                    return result
            with ex ->
                do! rt.CompensateTo 0
                ExceptionDispatchInfo.Capture(ex).Throw()
                return Unchecked.defaultof<Result<'a, 'e>>
        }

type SagaBuilder() =
    member _.Run(computation: SagaComputation<'a, 'e>) : SagaComputation<'a, 'e> =
        computation

    member _.Delay(f: unit -> SagaComputation<'a, 'e>) : SagaComputation<'a, 'e> =
        delaySaga f

    member _.Return(value: 'a) : SagaComputation<'a, 'e> =
        returnSaga value

    member _.ReturnFrom(computation: SagaComputation<'a, 'e>) : SagaComputation<'a, 'e> =
        computation

    member _.ReturnFrom(s: Step<'a, 'e>) : SagaComputation<'a, 'e> =
        stepToSaga s

    member _.Bind
        (
            computation: SagaComputation<'a, 'e>,
            f: 'a -> SagaComputation<'b, 'e>
        ) : SagaComputation<'b, 'e> =
        bindSaga computation f

    member _.Bind(s: Step<'a, 'e>, f: 'a -> SagaComputation<'b, 'e>) : SagaComputation<'b, 'e> =
        bindStep s f

    member _.Zero() : SagaComputation<unit, 'e> =
        zeroSaga ()

    member _.Combine
        (
            first: SagaComputation<'a, 'e>,
            second: SagaComputation<'b, 'e>
        ) : SagaComputation<'b, 'e> =
        combineSaga first second

    member _.Combine(first: Step<'a, 'e>, second: SagaComputation<'b, 'e>) : SagaComputation<'b, 'e> =
        combineStep first second

    member _.For(source: seq<'a>, body: 'a -> SagaComputation<'b, 'e>) : SagaComputation<unit, 'e> =
        forSaga source body

    member _.For(source: seq<'a>, body: 'a -> Step<'b, 'e>) : SagaComputation<unit, 'e> =
        forSaga source (fun item -> stepToSaga (body item))

    member _.TryWith
        (
            body: SagaComputation<'a, 'e>,
            handler: exn -> SagaComputation<'a, 'e>
        ) : SagaComputation<'a, 'e> =
        tryWithSaga body handler

let saga = SagaBuilder()
