module Solution

open System

type AsyncResultBuilder() =
    member _.Return(x: 'a) : Async<Result<'a, 'e>> =
        async { return Ok x }

    member _.ReturnFrom(m: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> = m

    member _.ReturnFrom(m: Result<'a, 'e>) : Async<Result<'a, 'e>> =
        async { return m }

    member _.Bind(m: Async<Result<'a, 'e>>, f: 'a -> Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> =
        async {
            let! r = m
            match r with
            | Error e -> return Error e
            | Ok x -> return! f x
        }

    member _.Bind(m: Async<'a>, f: 'a -> Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> =
        async {
            let! x = m
            return! f x
        }

    member _.Bind(m: Result<'a, 'e>, f: 'a -> Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> =
        async {
            match m with
            | Error e -> return Error e
            | Ok x -> return! f x
        }

    member _.Use(m: Async<Result<'a, 'e>>, f: 'a -> Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> when 'a :> IDisposable =
        async {
            let! r = m
            match r with
            | Error e -> return Error e
            | Ok resource ->
                try
                    let! result = f resource
                    return result
                finally
                    resource.Dispose()
        }

    member _.Zero() : Async<Result<unit, 'e>> =
        async { return Ok () }

    member _.Combine(m1: Async<Result<'a, 'e>>, m2: Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> =
        async {
            let! r1 = m1
            match r1 with
            | Error e -> return Error e
            | Ok _ -> return! m2
        }

    member _.Delay(f: unit -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async { return! f() }

let asyncResult = AsyncResultBuilder()
