module Solution

open System

type AsyncResultBuilder() =
    member _.Source(computation: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        computation

    member _.Return(value: 'a) : Async<Result<'a, 'e>> =
        async.Return(Ok value)

    member _.ReturnFrom(computation: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        computation

    member _.Bind(
        computation: Async<Result<'a, 'e>>,
        next: 'a -> Async<Result<'b, 'e>>
    ) : Async<Result<'b, 'e>> =
        async {
            let! result = computation

            match result with
            | Ok value -> return! next value
            | Error error -> return Error error
        }

    member _.Zero() : Async<Result<unit, 'e>> =
        async.Return(Ok ())

    member _.Delay(generator: unit -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async.Delay generator

    member _.Combine(
        first: Async<Result<unit, 'e>>,
        rest: Async<Result<'a, 'e>>
    ) : Async<Result<'a, 'e>> =
        async {
            let! result = first

            match result with
            | Ok () -> return! rest
            | Error error -> return Error error
        }

    member _.Using(
        resource: 'r,
        next: 'r -> Async<Result<'a, 'e>>
    ) : Async<Result<'a, 'e>> when 'r :> IDisposable =
        async.Using(resource, next)

[<AutoOpen>]
module AsyncResultSources =
    type AsyncResultBuilder with
        member _.Source(computation: Async<'a>) : Async<Result<'a, 'e>> =
            async {
                let! value = computation
                return Ok value
            }

        member _.Source(result: Result<'a, 'e>) : Async<Result<'a, 'e>> =
            async.Return result

let asyncResult = AsyncResultBuilder()
