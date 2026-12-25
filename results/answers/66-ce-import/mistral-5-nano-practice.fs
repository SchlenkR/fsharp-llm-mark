module Solution

open System

/// A source before it is bound by the asyncResult workflow.  Keeping plain
/// asynchronous values separate from asynchronous results lets Bind propagate
/// an Error without ever invoking its continuation.
type AsyncResultSource<'a, 'e> =
    | ResultSource of Async<Result<'a, 'e>>
    | ValueSource of Async<'a>

type AsyncResultBuilder() =
    // These two overloads are ordinary members.  In particular, the first one
    // takes precedence over the general Async<'a> extension below when the
    // source is Async<Result<_, _>>.
    member _.Source(source: Async<Result<'a, 'e>>) : AsyncResultSource<'a, 'e> =
        ResultSource source

    member _.Source(source: Result<'a, 'e>) : AsyncResultSource<'a, 'e> =
        ResultSource (async.Return source)

    member _.Bind(source: AsyncResultSource<'a, 'e>, next: 'a -> Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> =
        async {
            match source with
            | ResultSource work ->
                let! result = work
                match result with
                | Ok value -> return! next value
                | Error error -> return Error error
            | ValueSource work ->
                let! value = work
                return! next value
        }

    member _.Return(value: 'a) : Async<Result<'a, 'e>> =
        async.Return(Ok value)

    member _.ReturnFrom(source: AsyncResultSource<'a, 'e>) : Async<Result<'a, 'e>> =
        match source with
        | ResultSource work -> work
        | ValueSource work ->
            async {
                let! value = work
                return Ok value
            }

    member _.Zero() : Async<Result<unit, 'e>> =
        async.Return(Ok ())

    // Delay is what keeps both source expressions and ordinary code in the
    // block cold.  The body is invoked by the async computation on every start.
    member _.Delay(body: unit -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async {
            return! body ()
        }

    member _.Run(work: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> = work

    member _.Combine(first: Async<Result<unit, 'e>>, rest: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async {
            let! result = first
            match result with
            | Error error -> return Error error
            | Ok () -> return! rest
        }

    member _.Using(resource: 'r, body: 'r -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>>
        when 'r :> IDisposable =
        async {
            use _ = resource
            return! body resource
        }

// The general Source overload is an extension so that the more specific
// ordinary overload above wins for Async<Result<_, _>>.  AutoOpen makes it
// available to callers which open Solution, as in the usual CE usage.
[<AutoOpen>]
module AsyncResultSources =
    type AsyncResultBuilder with
        member _.Source(source: Async<'a>) : AsyncResultSource<'a, 'e> =
            ValueSource source

let asyncResult = AsyncResultBuilder()
