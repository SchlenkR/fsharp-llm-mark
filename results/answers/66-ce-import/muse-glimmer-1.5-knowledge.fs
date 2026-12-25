module Solution

open System

type AsyncResultBuilder() =
    member _.Bind(input: Async<Result<'a, 'e>>, f: 'a -> Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> =
        async {
            let! result = input
            match result with
            | Ok a -> return! f a
            | Error e -> return Error e
        }

    member _.Bind(input: Async<'a>, f: 'a -> Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> =
        async {
            let! a = input
            return! f a
        }

    member _.Bind(input: Result<'a, 'e>, f: 'a -> Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> =
        async {
            match input with
            | Ok a -> return! f a
            | Error e -> return Error e
        }

    member _.Return(value: 'a) : Async<Result<'a, 'e>> =
        async { return Ok value }

    member _.ReturnFrom(input: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        input

    member _.ReturnFrom(input: Result<'a, 'e>) : Async<Result<'a, 'e>> =
        async { return input }

    member _.Zero() : Async<Result<'a, 'e>> =
        async { return Ok Unchecked.defaultof<'a> }

    member _.Combine(first: Async<Result<'a, 'e>>, second: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async {
            let! result = first
            match result with
            | Ok _ -> return! second
            | Error e -> return Error e
        }

    member _.Delay(f: unit -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        Async.Delay f

    member _.Using(input: Async<Result<'a, 'e>>, f: 'a -> Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> when 'a :> IDisposable =
        async {
            let! result = input
            match result with
            | Error e -> return Error e
            | Ok resource ->
                try
                    return! f resource
                finally
                    resource.Dispose()
        }

    member _.Using(input: 'a, f: 'a -> Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> when 'a :> IDisposable =
        async {
            try
                return! f input
            finally
                input.Dispose()
        }

let asyncResult = AsyncResultBuilder()
