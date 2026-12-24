module Solution

open System

type AsyncResultBuilder() =
    member _.Return(value: 'a) : Async<Result<'a, 'e>> =
        async { return Ok value }

    member _.ReturnFrom(value: Result<'a, 'e>) : Async<Result<'a, 'e>> =
        async { return value }

    member _.ReturnFrom(source: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        source

    member _.Bind(
        source: Async<Result<'a, 'e>>,
        binder: 'a -> Async<Result<'b, 'e>>
    ) : Async<Result<'b, 'e>> =
        async {
            let! result = source
            match result with
            | Ok value -> return! binder value
            | Error error -> return Error error
        }

    member _.Bind(
        source: Async<'a>,
        binder: Func<'a, Async<Result<'b, 'e>>>
    ) : Async<Result<'b, 'e>> =
        async {
            let! value = source
            return! binder.Invoke(value)
        }

    member _.Bind(
        source: Result<'a, 'e>,
        binder: 'a -> Async<Result<'b, 'e>>
    ) : Async<Result<'b, 'e>> =
        async {
            match source with
            | Ok value -> return! binder value
            | Error error -> return Error error
        }

    member _.Using(
        resource: 'resource,
        binder: 'resource -> Async<Result<'a, 'e>>
    ) : Async<Result<'a, 'e>>
        when 'resource :> IDisposable =
        async {
            use r = resource
            return! binder r
        }

    member _.Using(
        resource: 'resource,
        binder: unit -> Async<Result<'a, 'e>>
    ) : Async<Result<'a, 'e>>
        when 'resource :> IDisposable =
        async {
            use _resource = resource
            return! binder()
        }

    member _.Zero() : Async<Result<unit, 'e>> =
        async { return Ok () }

    member _.Combine(
        left: Async<Result<unit, 'e>>,
        right: unit -> Async<Result<'a, 'e>>
    ) : Async<Result<'a, 'e>> =
        async {
            let! result = left
            match result with
            | Ok () -> return! right()
            | Error error -> return Error error
        }

    member _.Delay(f: unit -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async { return! f() }

    member _.Run(value: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        value

let asyncResult = AsyncResultBuilder()
