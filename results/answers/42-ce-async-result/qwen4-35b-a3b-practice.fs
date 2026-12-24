module Solution

open System

/// Computation expression builder for `Async<Result<'a, 'e>>`.
///
/// Design notes:
/// - The block type is `Async<Result<'a, 'e>>`, so building a block runs nothing;
///   every method only builds an `Async` description. Everything happens when the
///   `Async` is started, and again on each start.
/// - `let!`/`do!`/`use!`/`return!` sources are normalised through `Source`.
///   The identity overload for `Async<Result<'a,'e>>` is an ordinary member so it
///   wins over the general `Async<'a>` overload (which would otherwise wrap a
///   Result in another Ok). The general overloads live in an extension module.
/// - The first `Error` ends the block; nothing after it runs.
/// - Exceptions are never caught or turned into `Error`; they reach the caller.
type AsyncResultBuilder() =
    // Identity source: an Async that already holds a Result is treated as such.
    member _.Source(work: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> = work

    member _.Return(value: 'a) : Async<Result<'a, 'e>> =
        async { return Ok value }

    member _.ReturnFrom(work: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> = work

    member _.Zero() : Async<Result<unit, 'e>> =
        async { return Ok () }

    member _.Bind(work: Async<Result<'a, 'e>>, next: 'a -> Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> =
        async {
            let! r = work
            match r with
            | Ok v -> return! next v
            | Error e -> return Error e
        }

    member _.Combine(first: Async<Result<unit, 'e>>, rest: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async {
            let! r = first
            match r with
            | Ok () -> return! rest
            | Error e -> return Error e
        }

    member _.Delay(body: unit -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async.Delay(body)

    member _.Using(resource: 'r, body: 'r -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>>
            when 'r :> IDisposable =
        async.Using(resource, body)

    member _.TryWith(body: Async<Result<'a, 'e>>, handler: exn -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async.TryWith(body, handler)

    member _.TryFinally(body: Async<Result<'a, 'e>>, cleanup: unit -> unit) : Async<Result<'a, 'e>> =
        async.TryFinally(body, cleanup)

    member _.While(guard: unit -> bool, body: Async<Result<unit, 'e>>) : Async<Result<unit, 'e>> =
        let rec loop () =
            async {
                if guard () then
                    let! r = body
                    match r with
                    | Ok () -> return! loop ()
                    | Error e -> return Error e
                else
                    return Ok ()
            }
        loop ()

    member _.For(items: seq<'a>, body: 'a -> Async<Result<unit, 'e>>) : Async<Result<unit, 'e>> =
        let rec loop (enum: System.Collections.Generic.IEnumerator<'a>) =
            async {
                if enum.MoveNext () then
                    let! r = body enum.Current
                    match r with
                    | Ok () -> return! loop enum
                    | Error e -> return Error e
                else
                    return Ok ()
            }
        async.Delay (fun () -> async.Using (items.GetEnumerator (), fun enum -> loop enum))

let asyncResult = AsyncResultBuilder()

/// General source conversions for `let!`, `do!`, `use!`, `return!`, `match!`.
/// These are extension members so that the ordinary identity `Source` overload
/// for `Async<Result<'a,'e>>` is preferred when both would fit.
[<AutoOpen>]
module AsyncResultSources =
    type AsyncResultBuilder with
        // A plain Async<'a> becomes Async<Result<'a,'e>> holding Ok a.
        member _.Source(work: Async<'a>) : Async<Result<'a, 'e>> =
            async {
                let! r = work
                return Ok r
            }

        // A Result<'a,'e> becomes an Async that yields it.
        member _.Source(res: Result<'a, 'e>) : Async<Result<'a, 'e>> =
            async { return res }
