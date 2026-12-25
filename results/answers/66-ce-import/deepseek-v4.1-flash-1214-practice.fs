module Solution

open System

type AsyncResultBuilder() =
    member _.Return(value: 'a) : Async<Result<'a, 'e>> =
        async { return Ok value }

    member _.ReturnFrom(work: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        work

    member _.Zero() : Async<Result<unit, 'e>> =
        async { return Ok () }

    member _.Delay(body: unit -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async.Delay body

    member _.Run(work: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        work

    member _.Bind(work: Async<Result<'a, 'e>>, next: 'a -> Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> =
        async {
            let! result = work

            match result with
            | Ok value -> return! next value
            | Error error -> return Error error
        }

    member _.Combine(first: Async<Result<unit, 'e>>, rest: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async {
            let! result = first

            match result with
            | Ok () -> return! rest
            | Error error -> return Error error
        }

    member _.Using(resource: 'r, body: 'r -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async {
            try
                return! body resource
            finally
                if not (obj.ReferenceEquals(resource, null)) then
                    (resource :> IDisposable).Dispose()
        }

    member _.Source(work: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        work

    member _.Source(result: Result<'a, 'e>) : Async<Result<'a, 'e>> =
        async { return result }

[<AutoOpen>]
module AsyncResultSources =
    type AsyncResultBuilder with
        member _.Source(work: Async<'a>) : Async<Result<'a, 'e>> =
            async {
                let! value = work
                return Ok value
            }

let asyncResult = AsyncResultBuilder()
