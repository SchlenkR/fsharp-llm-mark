module Solution

open System

/// Builder for the `asyncResult` computation expression.
/// Blocks have type Async<Result<'a, 'e>>.
type AsyncResultBuilder() =

    // An Async holding a Result is always used as-is: this overload is more
    // specific than the plain Async one below.
    member _.Source(work: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> = work

    member _.Source(work: Async<'a>) : Async<Result<'a, 'e>> =
        async {
            let! value = work
            return Ok value
        }

    member _.Source(result: Result<'a, 'e>) : Async<Result<'a, 'e>> =
        async { return result }

    member _.Return(value: 'a) : Async<Result<'a, 'e>> =
        async { return Ok value }

    member _.Zero() : Async<Result<unit, 'e>> =
        async { return Ok () }

    // Deferring the body means building a block runs nothing; the body
    // (including the first source expression) is evaluated on every start.
    member _.Delay(body: unit -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async.Delay body

    member _.Bind(work: Async<Result<'a, 'e>>, next: 'a -> Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> =
        async {
            match! work with
            | Ok value -> return! next value
            | Error err -> return Error err
        }

    member _.BindReturn(work: Async<Result<'a, 'e>>, f: 'a -> 'b) : Async<Result<'b, 'e>> =
        async {
            match! work with
            | Ok value -> return Ok (f value)
            | Error err -> return Error err
        }

    member _.ReturnFrom(work: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> = work

    member _.ReturnFrom(result: Result<'a, 'e>) : Async<Result<'a, 'e>> =
        async { return result }

    member _.Combine(first: Async<Result<unit, 'e>>, rest: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async {
            match! first with
            | Ok () -> return! rest
            | Error err -> return Error err
        }

    // The resource keeps its concrete type (e.g. TextReader) and is disposed
    // exactly once, after the rest of the block has ended - be it through
    // success, an Error or an exception.
    member _.Using<'r, 'a, 'e when 'r :> IDisposable>
        (resource: 'r, body: 'r -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async {
            try
                return! body resource
            finally
                resource.Dispose()
        }

let asyncResult = AsyncResultBuilder()
