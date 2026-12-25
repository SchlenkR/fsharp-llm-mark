module Solution

type SagaContext() =
    let undos = ResizeArray<unit -> Async<unit>>()
    member internal _.Count = undos.Count
    member internal _.Push(entry: unit -> Async<unit>) = undos.Add(entry)
    member internal _.UndoTo(mark: int) : Async<unit> =
        async {
            while undos.Count > mark do
                let entry = undos.[undos.Count - 1]
                do! entry()
                undos.RemoveAt(undos.Count - 1)
        }
    member internal this.UndoAll() : Async<unit> = this.UndoTo(0)

type Step<'a,'e> internal (action: Async<Result<'a,'e>>, undo: 'a -> Async<unit>) =
    member internal _.Action = action
    member internal _.Undo = undo

let step (action: Async<Result<'a,'e>>) (undo: 'a -> Async<unit>) : Step<'a,'e> =
    Step(action, undo)

type SagaComputation<'a,'e> internal (run: SagaContext -> Async<Result<'a,'e>>) =
    member internal _.Run(ctx: SagaContext) = run ctx

type SagaBuilder() =
    member _.Delay(f: unit -> SagaComputation<'a,'e>) : SagaComputation<'a,'e> =
        SagaComputation(fun ctx -> async {
            let s = f()
            return! s.Run(ctx)
        })
    member _.Run(s: SagaComputation<'a,'e>) : SagaComputation<'a,'e> = s
    member _.Return(x: 'a) : SagaComputation<'a,'e> =
        SagaComputation(fun _ -> async.Return (Ok x))
    member _.ReturnFrom(s: SagaComputation<'a,'e>) : SagaComputation<'a,'e> = s
    member _.ReturnFrom(s: Step<'a,'e>) : SagaComputation<'a,'e> =
        SagaComputation(fun ctx -> async {
            let! r = s.Action
            match r with
            | Error e -> return Error e
            | Ok v ->
                ctx.Push(fun () -> s.Undo v)
                return Ok v
        })
    member _.Bind(s: Step<'a,'e>, f: 'a -> SagaComputation<'b,'e>) : SagaComputation<'b,'e> =
        SagaComputation(fun ctx -> async {
            let! r = s.Action
            match r with
            | Error e -> return Error e
            | Ok v ->
                ctx.Push(fun () -> s.Undo v)
                let! next = (f v).Run(ctx)
                return next
        })
    member _.Bind(s: SagaComputation<'a,'e>, f: 'a -> SagaComputation<'b,'e>) : SagaComputation<'b,'e> =
        SagaComputation(fun ctx -> async {
            let! r = s.Run(ctx)
            match r with
            | Error e -> return Error e
            | Ok v ->
                let! next = (f v).Run(ctx)
                return next
        })
    member _.Zero() : SagaComputation<unit,'e> =
        SagaComputation(fun _ -> async.Return (Ok ()))
    member _.Combine(a: SagaComputation<unit,'e>, b: SagaComputation<'b,'e>) : SagaComputation<'b,'e> =
        SagaComputation(fun ctx -> async {
            let! r = a.Run(ctx)
            match r with
            | Error e -> return Error e
            | Ok () -> return! b.Run(ctx)
        })
    member _.For(sequence: seq<'T>, body: 'T -> SagaComputation<unit,'e>) : SagaComputation<unit,'e> =
        SagaComputation(fun ctx -> async {
            let enumerator = sequence.GetEnumerator()
            let mutable result : Result<unit, 'e> = Ok ()
            let mutable running = true
            try
                while running do
                    if enumerator.MoveNext() then
                        let! r = (body enumerator.Current).Run(ctx)
                        match r with
                        | Ok () -> ()
                        | Error e ->
                            result <- Error e
                            running <- false
                    else
                        running <- false
            finally
                enumerator.Dispose()
            return result
        })
    member _.TryWith(body: SagaComputation<'a,'e>, handler: exn -> SagaComputation<'a,'e>) : SagaComputation<'a,'e> =
        SagaComputation(fun ctx -> async {
            let mark = ctx.Count
            try
                let! r = body.Run(ctx)
                return r
            with ex ->
                do! ctx.UndoTo(mark)
                let! h = (handler ex).Run(ctx)
                return h
        })

let saga = SagaBuilder()

module Saga =
    let run (s: SagaComputation<'a,'e>) : Async<Result<'a,'e>> =
        async {
            let ctx = SagaContext()
            try
                let! result = s.Run(ctx)
                match result with
                | Ok _ -> return result
                | Error _ ->
                    do! ctx.UndoAll()
                    return result
            with ex ->
                do! ctx.UndoAll()
                return raise ex
        }
