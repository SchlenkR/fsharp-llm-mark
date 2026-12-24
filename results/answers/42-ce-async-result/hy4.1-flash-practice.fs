module Solution

open System

type AsyncResultBuilder() =

    member _.Source(work: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> = work

    member _.Source(result: Result<'a, 'e>) : Async<Result<'a, 'e>> = async.Return result

    member _.Source(items: seq<'a>) : seq<'a> = items

    member _.Return(value: 'a) : Async<Result<'a, 'e>> = async.Return(Ok value)

    member _.ReturnFrom(work: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> = work

    member _.ReturnFromFinal(work: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> = work

    member _.Bind
        (
            work: Async<Result<'a, 'e>>,
            next: 'a -> Async<Result<'b, 'e>>
        ) : Async<Result<'b, 'e>> =
        async {
            let! result = work

            match result with
            | Ok value -> return! next value
            | Error error -> return Error error
        }

    member _.BindReturn
        (
            work: Async<Result<'a, 'e>>,
            convert: 'a -> 'b
        ) : Async<Result<'b, 'e>> =
        async {
            let! result = work

            match result with
            | Ok value -> return Ok(convert value)
            | Error error -> return Error error
        }

    member _.MergeSources
        (
            left: Async<Result<'a, 'e>>,
            right: Async<Result<'b, 'e>>
        ) : Async<Result<'a * 'b, 'e>> =
        async {
            let! first = left

            match first with
            | Error error -> return Error error
            | Ok a ->
                let! second = right

                match second with
                | Error error -> return Error error
                | Ok b -> return Ok(a, b)
        }

    member _.Zero() : Async<Result<unit, 'e>> = async.Return(Ok())

    member _.Delay(generator: unit -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async.Delay generator

    member _.Run(work: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> = work

    member _.Combine
        (
            first: Async<Result<unit, 'e>>,
            second: Async<Result<'a, 'e>>
        ) : Async<Result<'a, 'e>> =
        async {
            let! result = first

            match result with
            | Ok () -> return! second
            | Error error -> return Error error
        }

    member _.Using
        (
            resource: 'r,
            body: 'r -> Async<Result<'a, 'e>>
        ) : Async<Result<'a, 'e>> when 'r :> IDisposable =
        async.Using(resource, body)

    member _.TryWith
        (
            body: Async<Result<'a, 'e>>,
            handler: exn -> Async<Result<'a, 'e>>
        ) : Async<Result<'a, 'e>> =
        async.TryWith(body, handler)

    member _.TryFinally
        (
            body: Async<Result<'a, 'e>>,
            cleanup: unit -> unit
        ) : Async<Result<'a, 'e>> =
        async.TryFinally(body, cleanup)

    member _.While
        (
            guard: unit -> bool,
            body: Async<Result<unit, 'e>>
        ) : Async<Result<unit, 'e>> =
        async {
            let mutable error = None
            let mutable running = true

            while running && guard () do
                let! result = body

                match result with
                | Ok () -> ()
                | Error err ->
                    error <- Some err
                    running <- false

            match error with
            | Some err -> return Error err
            | None -> return Ok()
        }

    member _.For
        (
            items: seq<'a>,
            body: 'a -> Async<Result<unit, 'e>>
        ) : Async<Result<unit, 'e>> =
        async {
            let enumerator = items.GetEnumerator()

            try
                let mutable error = None
                let mutable running = true

                while running && enumerator.MoveNext() do
                    let! result = body enumerator.Current

                    match result with
                    | Ok () -> ()
                    | Error err ->
                        error <- Some err
                        running <- false

                match error with
                | Some err -> return Error err
                | None -> return Ok()
            finally
                enumerator.Dispose()
        }

[<AutoOpen>]
module AsyncResultSources =

    type AsyncResultBuilder with
        member _.Source(work: Async<'a>) : Async<Result<'a, 'e>> =
            async {
                let! value = work
                return Ok value
            }

let asyncResult = AsyncResultBuilder()
