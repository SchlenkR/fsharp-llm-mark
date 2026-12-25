module Solution

open System

type AsyncResultBuilder() =
    member _.Return(value: 'a) : Async<Result<'a, 'e>> =
        async { return Ok value }

    member _.ReturnFrom(source: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> = source

    member _.Zero() : Async<Result<unit, 'e>> =
        async { return Ok () }

    member _.Delay(body: unit -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async { return! body () }

    member _.Run(body: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> = body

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

    member _.Using(resource: 'r, body: 'r -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> when 'r :> System.IDisposable =
        async {
            try
                return! body resource
            finally
                let disposable = resource :> System.IDisposable
                if not (isNull (disposable :> obj)) then
                    disposable.Dispose()
        }

    member _.Source(source: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> = source

    member _.Source(result: Result<'a, 'e>) : Async<Result<'a, 'e>> =
        async { return result }

let asyncResult = AsyncResultBuilder()

[<AutoOpen>]
module AsyncResultSources =
    type AsyncResultBuilder with
        member _.Source(source: Async<'a>) : Async<Result<'a, 'e>> =
            async {
                let! value = source
                return Ok value
            }
