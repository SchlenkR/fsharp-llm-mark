module Solution

open System
open System.Collections.Generic
open System.Runtime.ExceptionServices

type UndoStack() =
    let items = ResizeArray<unit -> Async<unit>>()
    member _.Push(undo: unit -> Async<unit>) = items.Add(undo)
    member _.Count = items.Count
    member _.Pop() =
        let undo = items[items.Count - 1]
        items.RemoveAt(items.Count - 1)
        undo

type SagaComputation<'a, 'e> = SagaComputation of (UndoStack -> Async<Result<'a, 'e>>)

let private runComputation (SagaComputation f) (stack: UndoStack) = f stack

let private unwindTo (stack: UndoStack) (snapshot: int) : Async<unit> =
    async {
        while stack.Count > snapshot do
            let undo = stack.Pop()
            do! undo ()
    }

let private unwindAll (stack: UndoStack) : Async<unit> = unwindTo stack 0

type SagaBuilder() =
    member _.Return(value: 'a) : SagaComputation<'a, 'e> =
        SagaComputation(fun _ -> async { return Ok value })

    member _.ReturnFrom(comp: SagaComputation<'a, 'e>) : SagaComputation<'a, 'e> = comp

    member _.Bind(first: SagaComputation<'a, 'e>, next: 'a -> SagaComputation<'b, 'e>) : SagaComputation<'b, 'e> =
        SagaComputation(fun stack ->
            async {
                let! result = runComputation first stack
                match result with
                | Ok value -> return! runComputation (next value) stack
                | Error e -> return Error e
            })

    member _.BindReturn(first: SagaComputation<'a, 'e>, convert: 'a -> 'b) : SagaComputation<'b, 'e> =
        SagaComputation(fun stack ->
            async {
                let! result = runComputation first stack
                match result with
                | Ok value -> return Ok (convert value)
                | Error e -> return Error e
            })

    member _.Zero() : SagaComputation<unit, 'e> =
        SagaComputation(fun _ -> async { return Ok () })

    member _.Delay(body: unit -> SagaComputation<'a, 'e>) : SagaComputation<'a, 'e> =
        SagaComputation(fun stack ->
            async {
                let comp = body ()
                return! runComputation comp stack
            })

    member _.Run(comp: SagaComputation<'a, 'e>) : SagaComputation<'a, 'e> = comp

    member _.Combine(first: SagaComputation<unit, 'e>, rest: SagaComputation<'a, 'e>) : SagaComputation<'a, 'e> =
        SagaComputation(fun stack ->
            async {
                let! result = runComputation first stack
                match result with
                | Ok () -> return! runComputation rest stack
                | Error e -> return Error e
            })

    member _.For(items: seq<'a>, body: 'a -> SagaComputation<unit, 'e>) : SagaComputation<unit, 'e> =
        SagaComputation(fun stack ->
            async {
                use enumerator = items.GetEnumerator()
                let mutable stop = false
                let mutable result: Result<unit, 'e> = Ok ()
                while not stop do
                    if enumerator.MoveNext() then
                        let! r = runComputation (body enumerator.Current) stack
                        match r with
                        | Ok () -> ()
                        | Error e ->
                            result <- Error e
                            stop <- true
                    else
                        stop <- true
                return result
            })

    member _.TryWith(body: SagaComputation<'a, 'e>, handler: exn -> SagaComputation<'a, 'e>) : SagaComputation<'a, 'e> =
        SagaComputation(fun stack ->
            async {
                let snapshot = stack.Count
                let! outcome = Async.Catch (runComputation body stack)
                match outcome with
                | Choice1Of2 result -> return result
                | Choice2Of2 exn ->
                    do! unwindTo stack snapshot
                    return! runComputation (handler exn) stack
            })

let saga = SagaBuilder()

let step (action: Async<Result<'a, 'e>>) (undo: 'a -> Async<unit>) : SagaComputation<'a, 'e> =
    SagaComputation(fun stack ->
        async {
            let! result = action
            match result with
            | Ok value ->
                stack.Push(fun () -> undo value)
                return Ok value
            | Error e -> return Error e
        })

module Saga =
    let run (comp: SagaComputation<'a, 'e>) : Async<Result<'a, 'e>> =
        async {
            let stack = UndoStack()
            let! outcome = Async.Catch (runComputation comp stack)
            match outcome with
            | Choice1Of2 result ->
                match result with
                | Ok _ -> return result
                | Error _ ->
                    do! unwindAll stack
                    return result
            | Choice2Of2 exn ->
                do! unwindAll stack
                ExceptionDispatchInfo.Capture(exn).Throw()
                return raise exn
        }
