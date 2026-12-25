module Solution

open System

type AsyncResultBuilder() =
    member _.Source(work: Async<Result<'a, 'e>>) = work

    member _.Return value : Async<Result<'a, 'e>> = async.Return (Ok value)
    member _.ReturnFrom(work: Async<Result<'a, 'e>>) = work
    member _.Zero() : Async<Result<unit, 'e>> = async.Return (Ok ())
    member _.Delay(work: unit -> Async<Result<'a, 'e>>) = async.Delay work

    member _.Bind(work: Async<Result<'a, 'e>>, next: 'a -> Async<Result<'b, 'e>>) =
        async {
            match! work with
            | Ok value -> return! next value
            | Error error -> return Error error
        }

    member this.Combine(first: Async<Result<unit, 'e>>, second: Async<Result<'a, 'e>>) =
        this.Bind(first, fun () -> second)

    member _.Using(resource: #IDisposable, body: _ -> Async<Result<'a, 'e>>) =
        async {
            try
                let! result = body resource
                resource.Dispose()
                return result
            with error ->
                resource.Dispose()
                return failwith error.Message
        }

[<AutoOpen>]
module OtherSources =
    type AsyncResultBuilder with
        member _.Source(result: Result<'a, 'e>) = async.Return result

        member _.Source(work: Async<'a>) : Async<Result<'a, 'e>> =
            async {
                let! value = work
                return Ok value
            }

let asyncResult = AsyncResultBuilder()
