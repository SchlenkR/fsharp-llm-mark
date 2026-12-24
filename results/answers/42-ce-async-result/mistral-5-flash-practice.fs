module Solution

open System

type AsyncResultBuilder() =
    member _.Source(source: Async<Result<'a, 'e>>) = source

    member _.Return(value: 'a) : Async<Result<'a, 'e>> =
        async.Return(Ok value)

    member _.ReturnFrom(source: Async<Result<'a, 'e>>) = source

    member _.Bind(
        source: Async<Result<'a, 'e>>,
        next: 'a -> Async<Result<'b, 'e>>
    ) : Async<Result<'b, 'e>> =
        async {
            let! result = source

            match result with
            | Error error -> return Error error
            | Ok value -> return! next value
        }

    member _.Zero() : Async<Result<unit, 'e>> =
        async.Return(Ok ())

    member _.Delay(body: unit -> Async<Result<'a, 'e>>) =
        async.Delay(body)

    member _.Combine(
        first: Async<Result<unit, 'e>>,
        rest: Async<Result<'a, 'e>>
    ) : Async<Result<'a, 'e>> =
        async {
            let! result = first

            match result with
            | Error error -> return Error error
            | Ok () -> return! rest
        }

    member _.Using(
        resource: 'r,
        body: 'r -> Async<Result<'a, 'e>>
    ) : Async<Result<'a, 'e>> when 'r :> IDisposable =
        async.Using(resource, body)

[<AutoOpen>]
module AsyncResultSources =
    type AsyncResultBuilder with
        member _.Source(source: Async<'a>) : Async<Result<'a, 'e>> =
            async {
                let! value = source
                return Ok value
            }

        member _.Source(source: Result<'a, 'e>) : Async<Result<'a, 'e>> =
            async.Return(source)

let asyncResult = AsyncResultBuilder()
