module Solution

open System

type AsyncResultBuilder() =
    member _.Source(source: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        source

    member _.Source(source: Async<'a>) : Async<Result<'a, 'e>> =
        async {
            let! value = source
            return Ok value
        }

    member _.Source(source: Result<'a, 'e>) : Async<Result<'a, 'e>> =
        async.Return source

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
        source: Result<'a, 'e>,
        continuation: 'a -> Async<Result<'b, 'e>>
    ) : Async<Result<'b, 'e>> =
        async {
            match source with
            | Ok value -> return! continuation value
            | Error error -> return Error error
        }

    member _.Return(value: 'a) : Async<Result<'a, 'e>> =
        async.Return (Ok value)

    member _.ReturnFrom(source: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        source

    member _.ReturnFrom(source: Result<'a, 'e>) : Async<Result<'a, 'e>> =
        async.Return source

    member _.Zero() : Async<Result<unit, 'e>> =
        async.Return (Ok ())

    member _.Combine(
        first: Async<Result<'a, 'e>>,
        second: Async<Result<'b, 'e>>
    ) : Async<Result<'b, 'e>> =
        async {
            let! result = first
            match result with
            | Ok _ -> return! second
            | Error error -> return Error error
        }

    member _.Delay(f: unit -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async.Delay f

    member _.Run(f: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        f

    member _.Using<'a, 'b when 'a :> IDisposable>(
        resource: 'a,
        continuation: 'a -> Async<'b>
    ) : Async<'b> =
        async {
            try
                return! continuation resource
            finally
                if not (isNull (box resource)) then
                    (resource :> IDisposable).Dispose()
        }

let asyncResult = AsyncResultBuilder()
