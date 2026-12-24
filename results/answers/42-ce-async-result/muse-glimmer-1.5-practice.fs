module Solution

open System

type AsyncResultBuilder() =
    member _.Return(value: 'a) : Async<Result<'a, 'e>> = async { return Ok value }
    member _.Zero() : Async<Result<unit, 'e>> = async { return Ok () }
    member _.ReturnFrom(computation: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> = computation
    member _.ReturnFromFinal(computation: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> = computation

    member _.Source(computation: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> = computation

    member _.Delay(body: unit -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async { return! body () }

    member _.Run(computation: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> = computation

    member _.Bind(source: Async<Result<'a, 'e>>, next: 'a -> Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> =
        async {
            let! result = source
            match result with
            | Ok value -> return! next value
            | Error error -> return Error error
        }

    member _.BindReturn(source: Async<Result<'a, 'e>>, convert: 'a -> 'b) : Async<Result<'b, 'e>> =
        async {
            let! result = source
            match result with
            | Ok value -> return Ok (convert value)
            | Error error -> return Error error
        }

    member _.Combine(first: Async<Result<unit, 'e>>, rest: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async {
            let! result = first
            match result with
            | Ok () -> return! rest
            | Error error -> return Error error
        }

    member _.Using(resource: 'r, body: 'r -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> when 'r :> IDisposable =
        async {
            use _ = resource
            return! body resource
        }

    member _.TryWith(body: Async<Result<'a, 'e>>, handler: exn -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async {
            try
                return! body
            with error ->
                return! handler error
        }

    member _.TryFinally(body: Async<Result<'a, 'e>>, compensation: unit -> unit) : Async<Result<'a, 'e>> =
        async {
            try
                return! body
            finally
                compensation ()
        }

    member _.While(guard: unit -> bool, body: Async<Result<unit, 'e>>) : Async<Result<unit, 'e>> =
        async {
            let mutable result: Result<unit, 'e> = Ok ()
            while result |> Result.isOk && guard () do
                let! r = body
                result <- r
            return result
        }

    member _.For(items: seq<'a>, body: 'a -> Async<Result<unit, 'e>>) : Async<Result<unit, 'e>> =
        async {
            let mutable result: Result<unit, 'e> = Ok ()
            use enumerator = items.GetEnumerator()
            while result |> Result.isOk && enumerator.MoveNext() do
                let! r = body enumerator.Current
                result <- r
            return result
        }

[<AutoOpen>]
module AsyncResultSources =
    type AsyncResultBuilder with
        member _.Source(computation: Async<'a>) : Async<Result<'a, 'e>> =
            async {
                let! value = computation
                return Ok value
            }

        member _.Source(result: Result<'a, 'e>) : Async<Result<'a, 'e>> = async { return result }

let asyncResult = AsyncResultBuilder()
