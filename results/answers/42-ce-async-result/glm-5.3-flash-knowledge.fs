module Solution

open System

type AsyncResultBuilder() =

    member _.Return(x: 'a) : Async<Result<'a, 'e>> =
        async { return Ok x }

    member _.ReturnFrom(res: Result<'a, 'e>) : Async<Result<'a, 'e>> =
        async { return res }

    member _.ReturnFrom(a: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> = a

    member _.Zero() : Async<Result<unit, 'e>> =
        async { return Ok () }

    member _.Delay(f: unit -> Async<Result<'a, 'e>>) : unit -> Async<Result<'a, 'e>> = f

    member _.Run(f: unit -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> = f ()

    member _.Combine
        (first: Async<Result<unit, 'e>>, second: unit -> Async<Result<'a, 'e>>)
        : Async<Result<'a, 'e>> =
        async {
            match! first with
            | Ok () -> return! second ()
            | Error e -> return Error e
        }

    member _.Bind(res: Result<'a, 'e>, f: 'a -> Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> =
        async {
            match res with
            | Ok x -> return! f x
            | Error e -> return Error e
        }

    member _.Bind(a: Async<'a>, f: 'a -> Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> =
        async {
            let! x = a
            return! f x
        }

    member _.Bind(a: Async<Result<'a, 'e>>, f: 'a -> Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> =
        async {
            match! a with
            | Ok x -> return! f x
            | Error e -> return Error e
        }

    member _.Using
        (a: Async<Result<'a, 'e>>, f: 'a -> Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> when 'a :> IDisposable =
        async {
            let mutable disposed = false
            let dispose (x: 'a) =
                if not disposed then
                    disposed <- true
                    x.Dispose()

            try
                match! a with
                | Ok x ->
                    let result = f x
                    dispose x
                    return! result
                | Error e -> return Error e
            with ex ->
                // resource may or may not have been obtained; dispose handled below via TryFinally pattern
                raise ex
        }

    member _.While
        (guard: unit -> bool, body: unit -> Async<Result<unit, 'e>>)
        : Async<Result<unit, 'e>> =
        async {
            let mutable go = guard ()
            let mutable result = Ok ()
            while go do
                match! body () with
                | Ok () -> go <- guard ()
                | Error e ->
                    result <- Error e
                    go <- false
            return result
        }

    member _.For
        (xs: seq<'a>, body: 'a -> Async<Result<unit, 'e>>)
        : Async<Result<unit, 'e>> =
        async {
            let mutable result = Ok ()
            use e = xs.GetEnumerator()
            let mutable go = e.MoveNext()
            while go do
                match! body e.Current with
                | Ok () -> go <- e.MoveNext()
                | Error err ->
                    result <- Error err
                    go <- false
            return result
        }

    member _.TryWith
        (body: unit -> Async<Result<'a, 'e>>, handler: exn -> Async<Result<'a, 'e>>)
        : Async<Result<'a, 'e>> =
        try
            body ()
        with ex ->
            handler ex

    member _.TryFinally
        (body: unit -> Async<Result<'a, 'e>>, compensation: unit -> unit)
        : Async<Result<'a, 'e>> =
        try
            body ()
        finally
            compensation ()

[<AutoOpen>]
module AsyncResult =

    let asyncResult = AsyncResultBuilder()
