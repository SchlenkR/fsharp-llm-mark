module Solution

type Undo = unit -> Async<unit>

type SagaContext = {
    mutable Undos: Undo list
    mutable Depth: int
}

type SagaComputation<'a, 'e> = SagaContext -> Async<Result<'a, 'e>>

let private rollbackTo (ctx: SagaContext) (targetDepth: int) : Async<unit> =
    async {
        while ctx.Depth > targetDepth do
            match ctx.Undos with
            | u :: rest ->
                ctx.Undos <- rest
                ctx.Depth <- ctx.Depth - 1
                do! u()
            | [] ->
                ctx.Depth <- targetDepth
    }

let step (action: Async<Result<'a, 'e>>) (undo: 'a -> Async<unit>) : SagaComputation<'a, 'e> =
    fun ctx ->
        async {
            let! r = action
            match r with
            | Ok a ->
                ctx.Undos <- (fun () -> undo a) :: ctx.Undos
                ctx.Depth <- ctx.Depth + 1
                return Ok a
            | Error e ->
                return Error e
        }

type SagaBuilder() =
    member _.Bind(s: SagaComputation<'a, 'e>, f: 'a -> SagaComputation<'b, 'e>) : SagaComputation<'b, 'e> =
        fun ctx ->
            async {
                let! r = s ctx
                match r with
                | Ok a -> return! (f a) ctx
                | Error e -> return Error e
            }

    member _.Return<'a, 'e>(x: 'a) : SagaComputation<'a, 'e> =
        fun _ -> async { return Ok x }

    member _.ReturnFrom(s: SagaComputation<'a, 'e>) : SagaComputation<'a, 'e> = s

    member _.Zero<'e>() : SagaComputation<unit, 'e> =
        fun _ -> async { return Ok () }

    member _.Delay(f: unit -> SagaComputation<'a, 'e>) : SagaComputation<'a, 'e> =
        fun ctx ->
            async {
                let! r = (f()) ctx
                return r
            }

    member _.Run(s: SagaComputation<'a, 'e>) : SagaComputation<'a, 'e> = s

    member _.Combine(a: SagaComputation<unit, 'e>, b: SagaComputation<'a, 'e>) : SagaComputation<'a, 'e> =
        fun ctx ->
            async {
                let! r = a ctx
                match r with
                | Ok () -> return! b ctx
                | Error e -> return Error e
            }

    member _.For(sequence: seq<'a>, body: 'a -> SagaComputation<unit, 'e>) : SagaComputation<unit, 'e> =
        fun ctx ->
            async {
                use e = sequence.GetEnumerator()
                let mutable error: 'e option = None
                while error.IsNone && e.MoveNext() do
                    let! r = (body e.Current) ctx
                    match r with
                    | Ok () -> ()
                    | Error err -> error <- Some err
                match error with
                | Some err -> return Error err
                | None -> return Ok ()
            }

    member _.TryWith(body: SagaComputation<'a, 'e>, handler: exn -> SagaComputation<'a, 'e>) : SagaComputation<'a, 'e> =
        fun ctx ->
            async {
                let mark = ctx.Depth
                try
                    return! body ctx
                with ex ->
                    do! rollbackTo ctx mark
                    return! (handler ex) ctx
            }

let saga = SagaBuilder()

module Saga =
    let run (s: SagaComputation<'a, 'e>) : Async<Result<'a, 'e>> =
        async {
            let ctx = { Undos = []; Depth = 0 }
            try
                let! r = s ctx
                match r with
                | Ok a -> return Ok a
                | Error e ->
                    do! rollbackTo ctx 0
                    return Error e
            with ex ->
                do! rollbackTo ctx 0
                return raise ex
        }
