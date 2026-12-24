module Solution

open System

type AsyncResultBuilder() =

    member _.Return(value: 'a) : Async<Result<'a, 'e>> =
        async.Return(Ok value)

    member _.ReturnFrom(result: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        result

    member _.Zero() : Async<Result<unit, 'e>> =
        async.Return(Ok())

    member _.Delay(body: unit -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async.Delay body

    member _.Run(work: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        work

    member _.Bind
        (work: Async<Result<'a, 'e>>, next: 'a -> Async<Result<'b, 'e>>)
        : Async<Result<'b, 'e>> =
        async.Bind(work, function
            | Ok value -> next value
            | Error e -> async.Return(Error e))

    member _.BindReturn
        (work: Async<Result<'a, 'e>>, convert: 'a -> 'b)
        : Async<Result<'b, 'e>> =
        async.Bind(work, function
            | Ok value -> async.Return(Ok(convert value))
            | Error e -> async.Return(Error e))

    member _.Combine
        (first: Async<Result<unit, 'e>>, rest: Async<Result<'a, 'e>>)
        : Async<Result<'a, 'e>> =
        async.Bind(first, function
            | Ok () -> rest
            | Error e -> async.Return(Error e))

    member _.Using
        (resource: 'r, body: 'r -> Async<Result<'a, 'e>>)
        : Async<Result<'a, 'e>> when 'r :> IDisposable =
        async.Using(resource, body)

    member _.TryWith
        (body: Async<Result<'a, 'e>>, handler: exn -> Async<Result<'a, 'e>>)
        : Async<Result<'a, 'e>> =
        async.TryWith(body, handler)

    member _.TryFinally
        (body: Async<Result<'a, 'e>>, compensation: unit -> unit)
        : Async<Result<'a, 'e>> =
        async.TryFinally(body, compensation)

    member _.While
        (guard: unit -> bool, body: Async<Result<unit, 'e>>)
        : Async<Result<unit, 'e>> =
        let rec loop () =
            async {
                if guard () then
                    let! step = body

                    match step with
                    | Ok () -> return! loop ()
                    | Error e -> return Error e
                else
                    return Ok()
            }

        loop ()

    member _.For
        (items: seq<'t>, body: 't -> Async<Result<unit, 'e>>)
        : Async<Result<unit, 'e>> =
        async.Delay(fun () ->
            let enumerator = items.GetEnumerator()

            let rec loop () =
                async {
                    if enumerator.MoveNext() then
                        let! step = body enumerator.Current

                        match step with
                        | Ok () -> return! loop ()
                        | Error e -> return Error e
                    else
                        return Ok()
                }

            async.TryFinally(async.Delay loop, fun () -> enumerator.Dispose()))

    member _.Source(work: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        work

let asyncResult = AsyncResultBuilder()

[<AutoOpen>]
module AsyncResultSources =

    type AsyncResultBuilder with

        member _.Source(work: Async<'a>) : Async<Result<'a, 'e>> =
            async.Bind(work, fun value -> async.Return(Ok value))

        member _.Source(result: Result<'a, 'e>) : Async<Result<'a, 'e>> =
            async.Return result
