module Solution

open System
open System.Collections.Generic

type internal SagaContext() =
    let mutable undos: (unit -> Async<unit>) list = []
    let mutable count = 0

    member _.Count = count

    member _.Push(undo: unit -> Async<unit>) =
        undos <- undo :: undos
        count <- count + 1

    member _.Pop() =
        let undo = undos.Head
        undos <- undos.Tail
        count <- count - 1
        undo

let internal runUntil (next: unit -> Async<bool>) : Async<unit> =
    Async.FromContinuations(fun (ok, error, cancel) ->
        let gate = obj()
        let queue = Queue<(unit -> unit)>()
        let mutable draining = false
        let mutable finished = false

        let finish (callback: unit -> unit) =
            let shouldCall =
                lock gate (fun () ->
                    if finished then
                        false
                    else
                        finished <- true
                        queue.Clear()
                        true)
            if shouldCall then
                callback()

        let drain () =
            let mutable running = true
            while running do
                let mutable work: (unit -> unit) option = None
                lock gate (fun () ->
                    if finished || queue.Count = 0 then
                        draining <- false
                        running <- false
                    else
                        work <- Some(queue.Dequeue()))
                match work with
                | Some work ->
                    try
                        work()
                    with ex ->
                        finish (fun () -> error ex)
                | None -> ()

        let enqueue (work: unit -> unit) =
            let mutable start = false
            lock gate (fun () ->
                if not finished then
                    queue.Enqueue(work)
                    if not draining then
                        draining <- true
                        start <- true)
            if start then
                drain()

        let rec startNext () =
            let active = lock gate (fun () -> not finished)
            if active then
                try
                    let computation = next()
                    let onResult (cont: bool) =
                        enqueue (fun () ->
                            if cont then
                                startNext()
                            else
                                finish (fun () -> ok ()))
                    let onError (ex: exn) =
                        enqueue (fun () -> finish (fun () -> error ex))
                    let onCancel (ex: OperationCanceledException) =
                        enqueue (fun () -> finish (fun () -> cancel ex))
                    Async.StartWithContinuations(computation, onResult, onError, onCancel)
                with ex ->
                    finish (fun () -> error ex)

        enqueue (fun () -> startNext()))

let internal rollbackTo (context: SagaContext) mark =
    runUntil (fun () ->
        async {
            if context.Count > mark then
                let undo = context.Pop()
                let undoAsync = undo()
                do! undoAsync
                return context.Count > mark
            else
                return false
        })

type SagaComputation<'a,'e> internal (execute: SagaContext -> Async<Result<'a,'e>>) =
    member internal _.Execute(context: SagaContext) = execute context

let step (action: Async<Result<'a,'e>>) (undo: 'a -> Async<unit>) : SagaComputation<'a,'e> =
    SagaComputation(fun context -> async {
        let! result = action
        match result with
        | Ok value ->
            context.Push(fun () -> undo value)
            return Ok value
        | Error error ->
            return Error error
    })

let private delayed (f: unit -> SagaComputation<'a,'e>) : SagaComputation<'a,'e> =
    SagaComputation(fun context -> async {
        let inner = f()
        return! inner.Execute context
    })

let private tryWith
    (body: unit -> SagaComputation<'a,'e>)
    (handler: exn -> SagaComputation<'a,'e>)
    : SagaComputation<'a,'e> =
    SagaComputation(fun context -> async {
        let mark = context.Count
        try
            let inner = body()
            let! result = inner.Execute context
            return result
        with ex ->
            do! rollbackTo context mark
            let next = handler ex
            return! next.Execute context
    })

type SagaBuilder() =
    member _.Delay(f: unit -> SagaComputation<'a,'e>) : SagaComputation<'a,'e> =
        delayed f

    member _.Run(computation: SagaComputation<'a,'e>) : SagaComputation<'a,'e> =
        computation

    member _.Return(value: 'a) : SagaComputation<'a,'e> =
        SagaComputation(fun _ -> async.Return(Ok value))

    member _.ReturnFrom(computation: SagaComputation<'a,'e>) : SagaComputation<'a,'e> =
        computation

    member _.Bind
        (computation: SagaComputation<'a,'e>)
        (f: 'a -> SagaComputation<'b,'e>)
        : SagaComputation<'b,'e> =
        SagaComputation(fun context -> async {
            let! result = computation.Execute context
            match result with
            | Ok value ->
                let next = f value
                return! next.Execute context
            | Error error ->
                return Error error
        })

    member _.Zero() : SagaComputation<unit,'e> =
        SagaComputation(fun _ -> async.Return(Ok ()))

    member _.Combine
        (first: SagaComputation<unit,'e>)
        (second: SagaComputation<'a,'e>)
        : SagaComputation<'a,'e> =
        SagaComputation(fun context -> async {
            let! result = first.Execute context
            match result with
            | Ok _ ->
                return! second.Execute context
            | Error error ->
                return Error error
        })

    member _.For
        (sequence: seq<'T>)
        (f: 'T -> SagaComputation<unit,'e>)
        : SagaComputation<unit,'e> =
        SagaComputation(fun context -> async {
            use enumerator = sequence.GetEnumerator()
            let mutable failure: Result<unit,'e> option = None
            let next () =
                async {
                    if Option.isNone failure && enumerator.MoveNext() then
                        let current = enumerator.Current
                        let computation = f current
                        let! round = computation.Execute context
                        match round with
                        | Ok _ ->
                            return true
                        | Error error ->
                            failure <- Some(Error error)
                            return false
                    else
                        return false
                }
            let! () = runUntil next
            match failure with
            | Some result ->
                return result
            | None ->
                return Ok ()
        })

    member _.TryWith
        (body: unit -> SagaComputation<'a,'e>)
        (handler: exn -> SagaComputation<'a,'e>)
        : SagaComputation<'a,'e> =
        tryWith body handler

    member _.TryWith
        (body: SagaComputation<'a,'e>)
        (handler: exn -> SagaComputation<'a,'e>)
        : SagaComputation<'a,'e> =
        tryWith (fun () -> body) handler

let saga = SagaBuilder()

module Saga =
    let run (computation: SagaComputation<'a,'e>) : Async<Result<'a,'e>> =
        async {
            let context = SagaContext()
            let! outcome =
                async {
                    try
                        let! result = computation.Execute context
                        return Choice1Of2 result
                    with ex ->
                        return Choice2Of2 ex
                }
            match outcome with
            | Choice1Of2 (Ok value) ->
                return Ok value
            | Choice1Of2 (Error error) ->
                do! rollbackTo context 0
                return Error error
            | Choice2Of2 ex ->
                do! rollbackTo context 0
                return (raise ex)
        }
