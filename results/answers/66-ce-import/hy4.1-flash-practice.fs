module Solution

open System

type AsyncResultBuilder() =
    member _.Source(work: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        work

    member _.Return(value: 'a) : Async<Result<'a, 'e>> =
        async.Return(Ok value)

    member _.ReturnFrom(work: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        work

    member _.Zero() : Async<Result<unit, 'e>> =
        async.Return(Ok ())

    member _.Delay(body: unit -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async.Delay body

    member _.Run(work: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        work

    member _.Bind(source: Async<Result<'a, 'e>>, next: 'a -> Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> =
        async {
            let! result = source

            match result with
            | Ok value -> return! next value
            | Error error -> return Error error
        }

    member _.Combine(first: Async<Result<unit, 'e>>, second: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async {
            let! result = first

            match result with
            | Ok () -> return! second
            | Error error -> return Error error
        }

    member _.Using(resource: 'r, next: 'r -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> when 'r :> IDisposable =
        async {
            use current = resource
            return! next current
        }

[<AutoOpen>]
module AsyncResultSources =
    type AsyncResultBuilder with
        member _.Source(work: Async<'a>) : Async<Result<'a, 'e>> =
            async {
                let! value = work
                return Ok value
            }

        member _.Source(result: Result<'a, 'e>) : Async<Result<'a, 'e>> =
            async.Return result

let asyncResult = AsyncResultBuilder()
