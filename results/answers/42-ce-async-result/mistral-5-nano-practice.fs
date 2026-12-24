module Solution

open System

type AsyncResultBuilder() =
    member _.Return(value: 'a) : Async<Result<'a, 'e>> =
        async.Return(Ok value)

    member _.ReturnFrom(source: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        source

    member _.ReturnFrom(source: Result<'a, 'e>) : Async<Result<'a, 'e>> =
        async.Return source

    // This overload is an ordinary member so that it wins over the general
    // Async<'a> Source extension when 'a itself is a Result.
    member _.Source(source: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        source

    member _.Bind(
        source: Async<Result<'a, 'e>>,
        next: 'a -> Async<Result<'b, 'e>>
    ) : Async<Result<'b, 'e>> =
        async {
            let! result = source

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

    member _.Combine(
        first: Async<Result<unit, 'e>>,
        rest: Async<Result<'a, 'e>>
    ) : Async<Result<'a, 'e>> =
        async {
            let! result = first

            match result with
            | Ok () -> return! rest
            | Error error -> return Error error
        }

    member _.Using(
        resource: 'r,
        body: 'r -> Async<Result<'a, 'e>>
    ) : Async<Result<'a, 'e>> when 'r :> IDisposable =
        async {
            use _ = resource
            return! body resource
        }

    member _.TryWith(
        body: Async<Result<'a, 'e>>,
        handler: exn -> Async<Result<'a, 'e>>
    ) : Async<Result<'a, 'e>> =
        async.TryWith(body, handler)

    member _.TryFinally(
        body: Async<Result<'a, 'e>>,
        compensation: unit -> unit
    ) : Async<Result<'a, 'e>> =
        async.TryFinally(body, compensation)

    member _.While(
        guard: unit -> bool,
        body: Async<Result<unit, 'e>>
    ) : Async<Result<unit, 'e>> =
        let rec loop () =
            async {
                if guard () then
                    let! current = body

                    match current with
                    | Ok () -> return! loop ()
                    | Error error -> return Error error
                else
                    return Ok ()
            }

        loop ()

    member _.For(
        items: seq<'a>,
        body: 'a -> Async<Result<unit, 'e>>
    ) : Async<Result<unit, 'e>> =
        async {
            use enumerator = items.GetEnumerator()

            let rec loop () =
                async {
                    if enumerator.MoveNext() then
                        let! current = body enumerator.Current

                        match current with
                        | Ok () -> return! loop ()
                        | Error error -> return Error error
                    else
                        return Ok ()
                }

            return! loop ()
        }

[<AutoOpen>]
module AsyncResultSources =
    type AsyncResultBuilder with
        member _.Source(source: Async<'a>) : Async<Result<'a, 'e>> =
            async {
                let! value = source
                return Ok value
            }

        member _.Source(source: Result<'a, 'e>) : Async<Result<'a, 'e>> =
            async.Return source

let asyncResult = AsyncResultBuilder()
