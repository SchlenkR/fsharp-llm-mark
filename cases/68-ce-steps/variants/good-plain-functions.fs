module Solution

/// The undos of the completed steps, the latest first. Every start of a saga has its own.
type UndoLog() =
    let mutable undos: (unit -> Async<unit>) list = []

    member _.Add undo = undos <- undo :: undos

    /// Runs work with an empty list. After an exception only the steps of this work are undone.
    member this.Protect(work: unit -> Async<'r>, recover: exn -> Async<'r>) =
        async {
            let before = undos
            undos <- []

            try
                let! result = work ()
                undos <- undos @ before
                return result
            with error ->
                do! this.UndoAll()
                undos <- before
                return! recover error
        }

    member _.UndoAll() =
        async {
            let completed = undos
            undos <- []

            for undo in completed do
                do! undo ()
        }

type Saga<'a, 'e> = UndoLog -> Async<Result<'a, 'e>>

let step (action: Async<Result<'a, 'e>>) (undo: 'a -> Async<unit>) : Saga<'a, 'e> =
    fun log ->
        async {
            match! action with
            | Ok value ->
                log.Add(fun () -> undo value)
                return Ok value
            | Error error -> return Error error
        }

type SagaBuilder() =
    member _.Return(value: 'a) : Saga<'a, 'e> = fun _ -> async.Return (Ok value)
    member _.ReturnFrom(work: Saga<'a, 'e>) = work
    member _.Zero() : Saga<unit, 'e> = fun _ -> async.Return (Ok ())
    member _.Delay(create: unit -> Saga<'a, 'e>) = create
    member _.Run(create: unit -> Saga<'a, 'e>) : Saga<'a, 'e> = fun log -> async.Delay(fun () -> create () log)

    member _.Bind(work: Saga<'a, 'e>, next: 'a -> Saga<'b, 'e>) : Saga<'b, 'e> =
        fun log ->
            async {
                match! work log with
                | Ok value -> return! next value log
                | Error error -> return Error error
            }

    member this.Combine(first: Saga<unit, 'e>, second: unit -> Saga<'a, 'e>) = this.Bind(first, second)

    member _.For(items: 'item seq, body: 'item -> Saga<unit, 'e>) : Saga<unit, 'e> =
        fun log ->
            async {
                use items = items.GetEnumerator()
                let mutable result = Ok ()

                while result.IsOk && items.MoveNext() do
                    let! round = body items.Current log
                    result <- round

                return result
            }

    member _.TryWith(body: unit -> Saga<'a, 'e>, handler: exn -> Saga<'a, 'e>) : Saga<'a, 'e> =
        fun log -> log.Protect((fun () -> body () log), (fun error -> handler error log))

let saga = SagaBuilder()

module Saga =
    let run (work: Saga<'a, 'e>) : Async<Result<'a, 'e>> =
        async {
            let log = UndoLog()
            let! result = log.Protect((fun () -> work log), raise)

            if result.IsError then
                do! log.UndoAll()

            return result
        }
