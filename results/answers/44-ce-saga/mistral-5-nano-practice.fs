module Solution

type SagaContext() =
    let mutable compensations: (unit -> Async<unit>) list = []
    let mutable count = 0

    member internal _.Push(compensation: unit -> Async<unit>) =
        compensations <- compensation :: compensations
        count <- count + 1

    member internal _.Mark = count

    member internal _.RollbackTo(target: int) =
        async {
            while count > target do
                let compensation = List.head compensations
                compensations <- List.tail compensations
                count <- count - 1
                do! compensation ()
        }

type Saga<'a, 'e> internal (run: SagaContext -> Async<Result<'a, 'e>>) =
    member internal _.Run(context: SagaContext) = run context

let step (action: Async<Result<'a, 'e>>) (undo: 'a -> Async<unit>) : Saga<'a, 'e> =
    Saga(fun context ->
        async {
            let! result = action
            match result with
            | Ok value ->
                context.Push(fun () -> undo value)
                return Ok value
            | Error error ->
                return Error error
        })

type SagaBuilder() =
    member _.Return(value: 'a) : Saga<'a, 'e> =
        Saga(fun _ -> async.Return(Ok value))

    member _.ReturnFrom(work: Saga<'a, 'e>) : Saga<'a, 'e> = work

    member _.Bind(first: Saga<'a, 'e>, next: 'a -> Saga<'b, 'e>) : Saga<'b, 'e> =
        Saga(fun context ->
            async {
                let! result = first.Run context
                match result with
                | Ok value -> return! (next value).Run context
                | Error error -> return Error error
            })

    member _.Zero() : Saga<unit, 'e> =
        Saga(fun _ -> async.Return(Ok ()))

    member this.Combine(first: Saga<unit, 'e>, rest: Saga<'a, 'e>) : Saga<'a, 'e> =
        this.Bind(first, fun () -> rest)

    member _.Delay(body: unit -> Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun context ->
            async {
                return! (body ()).Run context
            })

    member _.Run(work: Saga<'a, 'e>) : Saga<'a, 'e> = work

    member _.While(guard: unit -> bool, body: Saga<unit, 'e>) : Saga<unit, 'e> =
        Saga(fun context ->
            async {
                let mutable result: Result<unit, 'e> = Ok ()
                let mutable running = true

                while running && guard () do
                    let! current = body.Run context
                    match current with
                    | Ok () -> ()
                    | Error error ->
                        result <- Error error
                        running <- false

                return result
            })

    member _.For(items: seq<'a>, body: 'a -> Saga<unit, 'e>) : Saga<unit, 'e> =
        Saga(fun context ->
            async {
                use enumerator = items.GetEnumerator()
                let mutable result: Result<unit, 'e> = Ok ()
                let mutable running = true

                while running && enumerator.MoveNext() do
                    let! current = (body enumerator.Current).Run context
                    match current with
                    | Ok () -> ()
                    | Error error ->
                        result <- Error error
                        running <- false

                return result
            })

    member _.TryWith(body: Saga<'a, 'e>, handler: exn -> Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun context ->
            async {
                let mark = context.Mark
                try
                    let! result = body.Run context
                    return result
                with error ->
                    do! context.RollbackTo(mark)
                    return! (handler error).Run context
            })

let saga = SagaBuilder()

module Saga =
    let run (work: Saga<'a, 'e>) : Async<Result<'a, 'e>> =
        async {
            let context = SagaContext()
            try
                let! result = work.Run context
                match result with
                | Ok value -> return Ok value
                | Error error ->
                    do! context.RollbackTo(0)
                    return Error error
            with error ->
                do! context.RollbackTo(0)
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error).Throw()
                return Unchecked.defaultof<Result<'a, 'e>>
        }
