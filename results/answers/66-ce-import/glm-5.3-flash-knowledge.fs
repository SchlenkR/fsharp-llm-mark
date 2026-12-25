module Solution

open System

/// Builder for the asyncResult computation expression.
/// A block has the type Async<Result<'a, 'e>>: steps take time and can fail.
type AsyncResultBuilder() =

    // return
    member _.Return(value: 'a) : Async<Result<'a, 'e>> =
        async.Return (Ok value)

    // return! with an Async<Result<_, _>>
    member _.ReturnFrom(computation: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        computation

    // return! with a Result<_, _>
    member _.ReturnFrom(result: Result<'a, 'e>) : Async<Result<'a, 'e>> =
        async.Return result

    // let! and do! with an Async<Result<_, _>>.
    // An Async holding a Result always resolves to this overload, also with let! _.
    member _.Bind(computation: Async<Result<'a, 'e>>, binder: 'a -> Async<Result<'u, 'e>>) : Async<Result<'u, 'e>> =
        async {
            let! result = computation
            match result with
            | Ok value -> return! binder value
            | Error error -> return Error error
        }

    // let! and do! with a plain Async<_>.
    member _.Bind(computation: Async<'a>, binder: 'a -> Async<Result<'u, 'e>>) : Async<Result<'u, 'e>> =
        async {
            let! value = computation
            return! binder value
        }

    // let! and do! with a Result<_, _>.
    member _.Bind(result: Result<'a, 'e>, binder: 'a -> Async<Result<'u, 'e>>) : Async<Result<'u, 'e>> =
        async {
            match result with
            | Ok value -> return! binder value
            | Error error -> return Error error
        }

    // use! with an Async<Result<_, _>> holding an IDisposable.
    // The resource is disposed exactly once, after success, after an Error and after an exception.
    member _.Using(resource: 'a, binder: 'a -> Async<Result<'u, 'e>>) : Async<Result<'u, 'e>> when 'a :> IDisposable =
        async {
            try
                return! binder resource
            finally
                resource.Dispose()
        }

    // Sequencing: when the first part ended with an Error, nothing after it runs.
    member _.Combine(first: Async<Result<'a, 'e>>, second: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async {
            let! result = first
            match result with
            | Ok _ -> return! second
            | Error error -> return Error error
        }

    // Building a block runs nothing; the body runs again with each start of the Async.
    member _.Delay(generator: unit -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async.Delay generator

    member _.Run(computation: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        computation

    // Supports if without else.
    member _.Zero() : Async<Result<'a, 'e>> =
        async.Return (Ok Unchecked.defaultof<'a>)

let asyncResult = AsyncResultBuilder()
