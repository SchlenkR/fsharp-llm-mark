module Solution

open System

module AsyncResult =
    let ofAsync (work: Async<'a>) : Async<Result<'a, 'e>> =
        async {
            let! value = work
            return Ok value
        }

    let bind (next: 'a -> Async<Result<'b, 'e>>) (work: Async<Result<'a, 'e>>) : Async<Result<'b, 'e>> =
        async {
            match! work with
            | Ok value -> return! next value
            | Error error -> return Error error
        }

type AsyncResultBuilder() =
    member _.Return(value: 'a) : Async<Result<'a, 'e>> = async { return Ok value }
    member _.ReturnFrom(work: Async<Result<'a, 'e>>) = work
    member _.ReturnFrom(result: Result<'a, 'e>) = async { return result }
    member _.Zero() : Async<Result<unit, 'e>> = async { return Ok () }

    member _.Bind(work: Async<Result<'a, 'e>>, next: 'a -> Async<Result<'b, 'e>>) = AsyncResult.bind next work

    member _.Delay(body: unit -> Async<Result<'a, 'e>>) = body
    member _.Run(body: unit -> Async<Result<'a, 'e>>) = async { return! body () }
    member _.Combine(first: Async<Result<unit, 'e>>, rest: unit -> Async<Result<'a, 'e>>) = AsyncResult.bind rest first

    member _.Using(resource: 'r, body: 'r -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> when 'r :> IDisposable =
        async {
            use opened = resource
            return! body opened
        }

[<AutoOpen>]
module AsyncResultBuilderExtensions =
    type AsyncResultBuilder with
        member _.Bind(work: Async<'a>, next: 'a -> Async<Result<'b, 'e>>) = AsyncResult.bind next (AsyncResult.ofAsync work)
        member _.Bind(result: Result<'a, 'e>, next: 'a -> Async<Result<'b, 'e>>) = AsyncResult.bind next (async.Return result)

let asyncResult = AsyncResultBuilder()
