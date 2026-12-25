module Solution

open System

type AsyncResultBuilder() =
    member _.Return<'a, 'e> (value: 'a) : Async<Result<'a, 'e>> =
        async.Return (Ok value)

    member _.ReturnFrom<'a, 'e> (source: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        source

    member _.ReturnFrom<'a, 'e> (source: Result<'a, 'e>) : Async<Result<'a, 'e>> =
        async.Return source

    [<System.Runtime.CompilerServices.OverloadResolutionPriority(1)>]
    member _.Bind<'a, 'b, 'e> (source: Async<Result<'a, 'e>>, body: 'a -> Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> =
        async {
            let! result = source
            match result with
            | Ok value -> return! body value
            | Error error -> return Error error
        }

    member _.Bind<'a, 'b, 'e> (source: Async<'a>, body: 'a -> Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> =
        async {
            let! value = source
            return! body value
        }

    member _.Bind<'a, 'b, 'e> (source: Result<'a, 'e>, body: 'a -> Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> =
        async {
            match source with
            | Ok value -> return! body value
            | Error error -> return Error error
        }

    member _.Zero<'e> () : Async<Result<unit, 'e>> =
        async.Return (Ok ())

    member _.Combine<'a, 'e> (first: Async<Result<unit, 'e>>, second: unit -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async {
            let! result = first
            match result with
            | Ok () -> return! second ()
            | Error error -> return Error error
        }

    member _.Delay<'a, 'e> (generator: unit -> Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        async.Delay generator

    member _.Run<'a, 'e> (computation: Async<Result<'a, 'e>>) : Async<Result<'a, 'e>> =
        computation

    member _.Using<'a, 'b, 'e when 'a :> IDisposable> (resource: 'a, body: 'a -> Async<Result<'b, 'e>>) : Async<Result<'b, 'e>> =
        async {
            let dispose () =
                if not (isNull (box resource)) then
                    resource.Dispose()

            let mutable failed = false
            try
                try
                    return! async.Delay (fun () -> body resource)
                with _ ->
                    failed <- true
                    reraise()
            finally
                if failed then
                    try
                        dispose ()
                    with _ ->
                        ()
                else
                    dispose ()
        }

let asyncResult = AsyncResultBuilder()
