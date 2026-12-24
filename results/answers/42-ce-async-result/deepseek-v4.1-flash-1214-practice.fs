module Solution

open System

type AsyncResultBuilder() =
    member _.Source(work: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> = work
    member _.Source(result: Result<'a, 'e>) : Async<Result<'a, 'e>> = async.Return result

    member _.Return(value: 'a) : Async<Result<'a, 'e>> =
        async.Return(Ok value)

    member _.ReturnFrom(work: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        work

    member _.Bind(work: Async<Result<'a, 'e>>, next: 'a -> Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> =
        async {
            let! result = work

            match result with
            | Ok value -> return! next value
            | Error error -> return Error error
        }

    member _.Zero() : Async<Result<unit, 'e>> =
        async.Return(Ok ())

    member _.Delay(body: unit -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async.Delay body

    member _.Run(work: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        work

    member _.Combine(first: Async<Result<unit, 'e>>, rest: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async {
            let! result = first

            match result with
            | Ok () -> return! rest
            | Error error -> return Error error
        }

    member _.Using(resource: 'r, body: 'r -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> when 'r :> IDisposable =
        async.TryFinally(
            async.Delay(fun () -> body resource),
            fun () ->
                if not (obj.ReferenceEquals(resource, null)) then
                    resource.Dispose()
        )

    member _.TryWith(body: Async<Result<'a, 'e>>, handler: exn -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async.TryWith(body, handler)

    member _.TryFinally(body: Async<Result<'a, 'e>>, cleanup: unit -> unit) : Async<Result<'a, 'e>> =
        async.TryFinally(body, cleanup)

    member _.While(condition: unit -> bool, body: Async<Result<unit, 'e>>) : Async<Result<unit, 'e>> =
        async {
            let mutable error = None

            while error.IsNone && condition () do
                let! result = body

                match result with
                | Ok () -> ()
                | Error e -> error <- Some e

            match error with
            | Some e -> return Error e
            | None -> return Ok ()
        }

    member _.For(items: seq<'a>, body: 'a -> Async<Result<unit, 'e>>) : Async<Result<unit, 'e>> =
        async {
            let mutable error = None

            use enumerator = items.GetEnumerator()

            while error.IsNone && enumerator.MoveNext() do
                let! result = body enumerator.Current

                match result with
                | Ok () -> ()
                | Error e -> error <- Some e

            match error with
            | Some e -> return Error e
            | None -> return Ok ()
        }

let asyncResult = AsyncResultBuilder()

[<AutoOpen>]
module AsyncResultSources =
    type AsyncResultBuilder with
        member _.Source(items: seq<'a>) : seq<'a> = items

        member _.Source(work: Async<'a>) : Async<Result<'a, 'e>> =
            async {
                let! value = work
                return Ok value
            }
