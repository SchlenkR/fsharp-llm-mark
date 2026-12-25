module Solution

open System

type AsyncResultBuilder() =
    member _.Bind(source: Async<Result<'a, 'e>>, binder: 'a -> Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> =
        async {
            let! r = source
            match r with
            | Ok x -> return! binder x
            | Error e -> return Error e
        }

    member _.Bind(source: Async<'a>, binder: 'a -> Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> =
        async {
            let! x = source
            return! binder x
        }

    member _.Bind(source: Result<'a, 'e>, binder: 'a -> Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> =
        async {
            match source with
            | Ok x -> return! binder x
            | Error e -> return Error e
        }

    member _.Return(value: 'a) : Async<Result<'a, 'e>> =
        async {
            return Ok value
        }

    member _.ReturnFrom(source: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        source

    member _.ReturnFrom(source: Result<'a, 'e>) : Async<Result<'a, 'e>> =
        async {
            return source
        }

    member _.Zero() : Async<Result<'a, 'e>> =
        async {
            return Ok (Unchecked.defaultof<'a>)
        }

    member _.Combine(source: Async<Result<'a, 'e>>, next: Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> =
        async {
            let! r = source
            match r with
            | Error e -> return Error e
            | Ok _ -> return! next
        }

    member _.Delay(f: unit -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        Async.Delay(f)

    member _.Use(source: Async<Result<'a, 'e>>, binder: 'a -> Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> when 'a :> IDisposable =
        async {
            let! r = source
            match r with
            | Error e -> return Error e
            | Ok resource ->
                try
                    let! result = binder resource
                    return result
                finally
                    resource.Dispose()
        }

let asyncResult = AsyncResultBuilder()
