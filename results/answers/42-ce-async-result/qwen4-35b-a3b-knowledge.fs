module Solution

open System

/// Computation expression builder for workflows described by `Async<Result<'T, 'E>>`.
///
/// Writing a block never runs anything: it only describes a workflow. The workflow
/// is executed when the returned `Async` is started, and it is executed again by
/// every start. The first `Error` ends the block and becomes the result of the
/// whole workflow, and nothing after it is run. Exceptions are never turned into
/// `Error`; they always travel to the caller. No thread is ever blocked.
[<Sealed>]
type AsyncResultBuilder() =

    /// Creates a successful asynchronous result. Backs `return`.
    member _.Return(value: 'T): Async<Result<'T, 'E>> =
        async { return Ok value }

    /// Uses an asynchronous result as the result of the block. Backs `return!`.
    member _.ReturnFrom(computation: Async<Result<'T, 'E>>): Async<Result<'T, 'E>> =
        computation

    /// Lifts a completed result into the workflow. Backs `return!`.
    member _.ReturnFrom(result: Result<'T, 'E>): Async<Result<'T, 'E>> =
        async { return result }

    /// Defers the creation of the workflow until the workflow is started.
    member _.Delay(build: unit -> Async<Result<'T, 'E>>): Async<Result<'T, 'E>> =
        async { return! build () }

    /// The empty workflow, used by `if` expressions written without an `else` branch.
    member _.Zero(): Async<Result<'T, 'E>> =
        async { return Ok (Unchecked.defaultof<'T>) }

    /// Binds an asynchronous result. An `Error` ends the block immediately.
    member _.Bind(computation: Async<Result<'T, 'E>>, binder: 'T -> Async<Result<'U, 'E>>): Async<Result<'U, 'E>> =
        async {
            let! result = computation
            match result with
            | Ok value -> return! binder value
            | Error error -> return Error error
        }

    /// Binds a plain asynchronous computation and wraps its value in `Ok`.
    member _.Bind(computation: Async<'T>, binder: 'T -> Async<Result<'U, 'E>>): Async<Result<'U, 'E>> =
        async {
            let! value = computation
            return! binder value
        }

    /// Binds a completed result. An `Error` ends the block immediately.
    member _.Bind(result: Result<'T, 'E>, binder: 'T -> Async<Result<'U, 'E>>): Async<Result<'U, 'E>> =
        async {
            match result with
            | Ok value -> return! binder value
            | Error error -> return Error error
        }

    /// Runs the first computation and, unless it failed, the rest of the block.
    member _.Combine(computation: Async<Result<'T, 'E>>, rest: unit -> Async<Result<'T, 'E>>): Async<Result<'T, 'E>> =
        async {
            let! result = computation
            match result with
            | Ok _ -> return! rest ()
            | Error error -> return Error error
        }

    /// Binds a disposable resource carried by an asynchronous result.
    /// The resource is disposed exactly once, when the block ends: after a success,
    /// after an `Error` and after an exception.
    member _.Use(computation: Async<Result<'Resource, 'E>>, binder: 'Resource -> Async<Result<'T, 'E>>): Async<Result<'T, 'E>>
            when 'Resource :> IDisposable =
        let scoped resource =
            async {
                try
                    return! binder resource
                finally
                    (resource :> IDisposable).Dispose()
            }

        async {
            let! result = computation
            match result with
            | Error error -> return Error error
            | Ok resource -> return! scoped resource
        }

    /// Supports plain `use` bindings written inside a block.
    member _.Using(resource: IDisposable, binder: unit -> Async<Result<'T, 'E>>): Async<Result<'T, 'E>> =
        async {
            try
                return! binder ()
            finally
                resource.Dispose()
        }

    /// Intercepts an exception, but only when the block asks for it explicitly.
    member _.TryWith(computation: Async<Result<'T, 'E>>, handler: exn -> Async<Result<'T, 'E>>): Async<Result<'T, 'E>> =
        async {
            try
                return! computation
            with error ->
                return! handler error
        }

    /// Runs the compensation when the block ends, whatever the outcome.
    member _.TryFinally(computation: Async<Result<'T, 'E>>, compensation: unit -> unit): Async<Result<'T, 'E>> =
        async {
            try
                return! computation
            finally
                compensation ()
        }

/// The `asyncResult` computation expression builder for `Async<Result<'T, 'E>>`.
let asyncResult = AsyncResultBuilder()
