module Solution

open System

type AsyncResultBuilder() =
    member _.Return(value: 'a) : Async<Result<'a, 'e>> =
        async.Return (Ok value)

    member _.ReturnFrom(source: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        source

    member _.ReturnFrom(source: Result<'a, 'e>) : Async<Result<'a, 'e>> =
        async.Return source

    member _.Zero() : Async<Result<unit, 'e>> =
        async.Return (Ok ())

    member _.Bind(
        source: Async<Result<'a, 'e>>,
        continuation: 'a -> Async<Result<'b, 'e>>
    ) : Async<Result<'b, 'e>> =
        async {
            let! result = source
            match result with
            | Ok value -> return! continuation value
            | Error error -> return Error error
        }

    member _.Bind(
        source: Async<'a>,
        continuation: 'a -> Async<Result<'b, 'e>>
    ) : Async<Result<'b, 'e>> =
        async {
            let! value = source
            return! continuation value
        }

    member _.Bind(
        source: Result<'a, 'e>,
        continuation: 'a -> Async<Result<'b, 'e>>
    ) : Async<Result<'b, 'e>> =
        async {
            match source with
            | Ok value -> return! continuation value
            | Error error -> return Error error
        }

    member _.Combine(
        first: Async<Result<unit, 'e>>,
        second: Async<Result<'a, 'e>>
    ) : Async<Result<'a, 'e>> =
        async {
            let! result = first
            match result with
            | Ok () -> return! second
            | Error error -> return Error error
        }

    member _.Delay(generator: unit -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async {
            return! generator ()
        }

    member _.Using(
        resource: 'resource,
        body: 'resource -> Async<Result<'a, 'e>>
    ) : Async<Result<'a, 'e>> when 'resource :> IDisposable =
        async {
            use resource = resource
            return! body resource
        }

let asyncResult = AsyncResultBuilder()
