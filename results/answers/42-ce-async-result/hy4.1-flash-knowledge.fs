module Solution

open System

type AsyncResultBuilderBase() =
    member _.Bind<'a, 'b, 'e>
        (
            source: Async<'a>,
            continuation: 'a -> Async<Result<'b, 'e>>
        ) : Async<Result<'b, 'e>> =
        async {
            let! value = source
            return! continuation value
        }

type AsyncResultBuilderResultContinuationBase() =
    inherit AsyncResultBuilderBase()

    member _.Bind<'a, 'b, 'e>
        (
            source: Async<Result<'a, 'e>>,
            continuation: Result<'a, 'e> -> Async<Result<'b, 'e>>
        ) : Async<Result<'b, 'e>> =
        async {
            let! result = source
            match result with
            | Ok _ -> return! continuation result
            | Error error -> return Error error
        }

type AsyncResultBuilder() =
    inherit AsyncResultBuilderResultContinuationBase()

    member _.Bind<'a, 'b, 'e>
        (
            source: Async<Result<'a, 'e>>,
            continuation: 'a -> Async<Result<'b, 'e>>
        ) : Async<Result<'b, 'e>> =
        async {
            let! result = source
            match result with
            | Ok value -> return! continuation value
            | Error error -> return Error error
        }

    member _.Bind<'a, 'b, 'e>
        (
            source: Result<'a, 'e>,
            continuation: 'a -> Async<Result<'b, 'e>>
        ) : Async<Result<'b, 'e>> =
        match source with
        | Ok value -> async.Delay(fun () -> continuation value)
        | Error error -> async.Return(Error error)

    member _.Return<'a, 'e>(value: 'a) : Async<Result<'a, 'e>> =
        async.Return(Ok value)

    member _.ReturnFrom<'a, 'e>(computation: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        computation

    member _.ReturnFrom<'a, 'e>(result: Result<'a, 'e>) : Async<Result<'a, 'e>> =
        async.Return result

    member _.Zero<'e>() : Async<Result<unit, 'e>> =
        async.Return(Ok ())

    member _.Combine<'a, 'b, 'e>
        (
            first: Async<Result<'a, 'e>>,
            second: Async<Result<'b, 'e>>
        ) : Async<Result<'b, 'e>> =
        async {
            let! firstResult = first
            match firstResult with
            | Ok _ -> return! second
            | Error error -> return Error error
        }

    member _.Delay<'a, 'e>(generator: unit -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async.Delay generator

    member _.Run<'a, 'e>(computation: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        computation

    member _.Using<'resource, 'a, 'e when 'resource :> IDisposable>
        (
            resource: 'resource,
            body: 'resource -> Async<Result<'a, 'e>>
        ) : Async<Result<'a, 'e>> =
        async.TryFinally(
            async.Delay(fun () -> body resource),
            fun () ->
                if not (isNull (box resource)) then
                    resource.Dispose()
        )

    member _.TryWith<'a, 'e>
        (
            computation: Async<Result<'a, 'e>>,
            handler: exn -> Async<Result<'a, 'e>>
        ) : Async<Result<'a, 'e>> =
        async.TryWith(computation, handler)

    member _.TryFinally<'a, 'e>
        (
            computation: Async<Result<'a, 'e>>,
            compensation: unit -> unit
        ) : Async<Result<'a, 'e>> =
        async.TryFinally(computation, compensation)

let asyncResult = AsyncResultBuilder()
