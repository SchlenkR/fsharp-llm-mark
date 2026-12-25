module Solution

open System

/// Builder for computation expressions whose blocks have type
/// `Async<Result<'a, 'e>>`: steps may take time (async) and may fail (Result).
///
/// A block is translated directly into `Async<Result<..>>`, so building a block
/// runs nothing; all work happens when the resulting `Async` is started (and
/// again on every start). No thread is ever blocked.
type AsyncResultBuilder() =

    /// `return value`
    member _.Return(value: 'a) : Async<Result<'a, 'e>> =
        async { return Ok value }

    /// `return!` of an already-lifted computation.
    member _.ReturnFrom(computation: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        computation

    /// `return!` of a plain `Result`.
    member _.ReturnFrom(result: Result<'a, 'e>) : Async<Result<'a, 'e>> =
        async { return result }

    /// `let!`/`do!`/`use!` binding. The first `Error` ends the block: `next` is
    /// not invoked, so nothing after the failing step runs. Exceptions from the
    /// computation propagate unchanged (never converted into `Error`).
    member _.Bind(computation: Async<Result<'a, 'e>>, next: 'a -> Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> =
        async {
            let! result = computation
            match result with
            | Ok value -> return! next value
            | Error e -> return Error e
        }

    /// `Zero`, used for `if` without `else`.
    member _.Zero() : Async<Result<unit, 'e>> =
        async { return Ok () }

    /// Delays evaluation of a nested computation-expression body. The thunk is
    /// only invoked when the resulting computation is started, never while the
    /// block is being built.
    member _.Delay(computation: unit -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async { return! computation() }

    /// Sequencing: run `first`; if it fails, its error becomes the block's
    /// result and `rest` is not run.
    member _.Combine(first: Async<Result<unit, 'e>>, rest: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async {
            let! firstResult = first
            match firstResult with
            | Ok () -> return! rest
            | Error e -> return Error e
        }

    /// `use! resource = computation`. The resource is disposed exactly once,
    /// when the rest of the block has finished: after success, after an
    /// `Error`, and after an exception (the async `use` binding disposes on
    /// normal completion, on an `Error` value, and on exception alike).
    member _.Using(resource: 'r, binder: 'r -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> when 'r :> IDisposable =
        async {
            use _ = resource
            return! binder resource
        }

    /// Source for `Async<Result<'a,'e>>`: binds as the first kind, unchanged.
    ///
    /// This is an ordinary member so that it always wins over the general
    /// `Async<'a>` extension members below: an `Async` holding a `Result` must
    /// bind as the first kind even when its value is discarded with `let! _`.
    member _.Source(computation: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        computation

/// General sources for `let!`/`do!`/`return!`/`use!`, declared as extension
/// members so that the special `Async<Result<'a,'e>>` ordinary member above can
/// win. `[<AutoOpen>]` makes them available wherever `Solution` is in scope,
/// e.g. after `open Solution`.
[<AutoOpen>]
module GeneralSources =

    type AsyncResultBuilder with

        /// Source for a plain `Async<'a>`: the value is lifted into `Ok`.
        member _.Source(computation: Async<'a>) : Async<Result<'a, 'e>> =
            async {
                let! value = computation
                return Ok value
            }

        /// Source for a plain `Result<'a,'e>`: lifted into `Async`.
        member _.Source(result: Result<'a, 'e>) : Async<Result<'a, 'e>> =
            async { return result }

let asyncResult = AsyncResultBuilder()
