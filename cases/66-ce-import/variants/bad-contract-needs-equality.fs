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

    member _.Combine(first: Async<Result<unit, 'e>>, second: Async<Result<'a, 'e>>) =
        async {
            let! result = first

            if result = Ok () then
                return! second
            else
                return Result.map (fun () -> Unchecked.defaultof<'a>) result
        }

    member _.Using(resource: #IDisposable, body: _ -> Async<Result<'a, 'e>>) = async.Using(resource, body)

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
