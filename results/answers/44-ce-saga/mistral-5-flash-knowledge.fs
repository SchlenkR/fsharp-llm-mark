module Solution

type Saga<'a, 'e> = ResizeArray<Async<unit>> -> Async<Result<'a, 'e>>

module private SagaImplementation =

    let undoFrom (completed: ResizeArray<Async<unit>>) (marker: int) =
        async {
            while completed.Count > marker do
                let index = completed.Count - 1
                let undo = completed.[index]
                do! undo
                completed.RemoveAt(index)
        }

    let run (work: Saga<'a, 'e>) : Async<Result<'a, 'e>> =
        async {
            let completed = ResizeArray<Async<unit>>()

            try
                let! result = work completed

                match result with
                | Ok _ ->
                    return result
                | Error _ ->
                    do! undoFrom completed 0
                    return result
            with ex ->
                do! undoFrom completed 0
                return (raise ex)
        }

type SagaBuilder() =

    member _.Delay(f: unit -> Saga<'a, 'e>) : Saga<'a, 'e> =
        fun completed ->
            async {
                let! result = (f ()) completed
                return result
            }

    member _.Run(work: Saga<'a, 'e>) : Saga<'a, 'e> =
        work

    member _.Return(value: 'a) : Saga<'a, 'e> =
        fun _ -> async.Return(Ok value)

    member _.ReturnFrom(work: Saga<'a, 'e>) : Saga<'a, 'e> =
        work

    member _.Bind(work: Saga<'a, 'e>, f: 'a -> Saga<'b, 'e>) : Saga<'b, 'e> =
        fun completed ->
            async {
                let! result = work completed

                match result with
                | Ok value ->
                    let! next = (f value) completed
                    return next
                | Error error ->
                    return Error error
            }

    member _.Zero() : Saga<unit, 'e> =
        fun _ -> async.Return(Ok ())

    member _.Combine(first: Saga<unit, 'e>, second: Saga<'a, 'e>) : Saga<'a, 'e> =
        fun completed ->
            async {
                let! firstResult = first completed

                match firstResult with
                | Ok () ->
                    let! secondResult = second completed
                    return secondResult
                | Error error ->
                    return Error error
            }

    member _.IfThenElse(condition: bool, thenWork: Saga<unit, 'e>) : Saga<unit, 'e> =
        fun completed ->
            async {
                if condition then
                    let! result = thenWork completed
                    return result
                else
                    return Ok ()
            }

    member _.IfThenElse(
        condition: bool,
        thenWork: Saga<'a, 'e>,
        elseWork: Saga<'a, 'e>
    ) : Saga<'a, 'e> =
        fun completed ->
            async {
                if condition then
                    let! result = thenWork completed
                    return result
                else
                    let! result = elseWork completed
                    return result
            }

    member _.For(sequence: seq<'t>, body: 't -> Saga<unit, 'e>) : Saga<unit, 'e> =
        fun completed ->
            async {
                use enumerator = sequence.GetEnumerator()
                let mutable running = true
                let mutable result: Result<unit, 'e> = Ok ()

                while running do
                    if enumerator.MoveNext() then
                        let! current = (body enumerator.Current) completed

                        match current with
                        | Ok () -> ()
                        | Error error ->
                            result <- Error error
                            running <- false
                    else
                        running <- false

                return result
            }

    member _.While(guard: unit -> bool, body: Saga<unit, 'e>) : Saga<unit, 'e> =
        fun completed ->
            async {
                let mutable running = true
                let mutable result: Result<unit, 'e> = Ok ()

                while running && guard () do
                    let! current = body completed

                    match current with
                    | Ok () -> ()
                    | Error error ->
                        result <- Error error
                        running <- false

                return result
            }

    member _.TryWith(body: Saga<'a, 'e>, handler: exn -> Saga<'a, 'e>) : Saga<'a, 'e> =
        fun completed ->
            async {
                let marker = completed.Count

                try
                    let! result = body completed
                    return result
                with ex ->
                    do! SagaImplementation.undoFrom completed marker
                    let! handled = (handler ex) completed
                    return handled
            }

let saga = SagaBuilder()

let step (action: Async<Result<'a, 'e>>) (undo: 'a -> Async<unit>) : Saga<'a, 'e> =
    fun completed ->
        async {
            let! result = action

            match result with
            | Ok value ->
                completed.Add(undo value)
                return Ok value
            | Error error ->
                return Error error
        }

module Saga =

    let run (work: Saga<'a, 'e>) : Async<Result<'a, 'e>> =
        SagaImplementation.run work
