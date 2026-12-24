module Solution

open System

type AsyncResultBuilder() =

    member _.Return(x: 'a) : Async<Result<'a, 'e>> =
        async { return Ok x }

    member _.ReturnFrom(x: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> = x

    member _.ReturnFrom(x: Result<'a, 'e>) : Async<Result<'a, 'e>> =
        async { return x }

    member _.Bind(f: 'a -> Async<Result<'b, 'e>>) (x: Async<Result<'a, 'e>>) : Async<Result<'b, 'e>> =
        async {
            let! r = x
            match r with
            | Ok v -> return! f v
            | Error e -> return Error e
        }

    member _.Bind(f: 'a -> Async<Result<'b, 'e>>) (x: Async<'a>) : Async<Result<'b, 'e>> =
        async {
            let! v = x
            return! f v
        }

    member _.Bind(f: 'a -> Async<Result<'b, 'e>>) (x: Result<'a, 'e>) : Async<Result<'b, 'e>> =
        match x with
        | Ok v -> f v
        | Error e -> async { return Error e }

    member _.Use(f: 'a -> Async<Result<'b, 'e>>) (x: Async<Result<'a, 'e>>) : Async<Result<'b, 'e>> when 'a :> IDisposable =
        async {
            let! r = x
            match r with
            | Ok v ->
                try
                    return! f v
                finally
                    v.Dispose()
            | Error e -> return Error e
        }

    member _.Delay(f: unit -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async { return! f () }

    member _.Run(x: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> = x

    member _.Zero() : Async<Result<unit, 'e>> =
        async { return Ok () }

    member _.Combine(x: Async<Result<unit, 'e>>) (y: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async {
            let! r = x
            match r with
            | Ok () -> return! y
            | Error e -> return Error e
        }

    member _.IfThen(condition: bool) (x: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        if condition then x else async { return Ok Unchecked.defaultof<'a> }

    member _.IfThenElse(condition: bool) (x: Async<Result<'a, 'e>>) (y: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        if condition then x else y

let asyncResult = AsyncResultBuilder()
