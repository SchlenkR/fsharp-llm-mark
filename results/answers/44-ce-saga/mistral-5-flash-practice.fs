module Solution

open System
open System.Runtime.ExceptionServices

/// A saga is delayed work which adds its completed undo actions to the
/// stack supplied by the run that is currently executing it.
type Saga<'a, 'e> =
    | Saga of (ResizeArray<Async<unit>> -> Async<Result<'a, 'e>>)

module private SagaImplementation =
    let undoFrom (completed: ResizeArray<Async<unit>>) count =
        async {
            while completed.Count > count do
                let index = completed.Count - 1
                let undo = completed[index]
                completed.RemoveAt(index)
                do! undo
        }

    let undoAll completed = undoFrom completed 0

/// Creates one compensatable step.
let step (action: Async<Result<'a, 'e>>) (undo: 'a -> Async<unit>) : Saga<'a, 'e> =
    Saga(fun completed ->
        async {
            let! result = action
            match result with
            | Ok value ->
                completed.Add(undo value)
                return Ok value
            | Error error ->
                return Error error
        })

type SagaBuilder() =
    member _.Return(value: 'a) : Saga<'a, 'e> =
        Saga(fun _ -> async.Return(Ok value))

    member _.ReturnFrom(work: Saga<'a, 'e>) = work

    member _.Zero() : Saga<unit, 'e> =
        Saga(fun _ -> async.Return(Ok ()))

    member _.Delay(body: unit -> Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun completed ->
            async {
                let work = body ()
                return! match work with Saga run -> run completed
            })

    member _.Bind(work: Saga<'a, 'e>, next: 'a -> Saga<'b, 'e>) : Saga<'b, 'e> =
        Saga(fun completed ->
            async {
                let! result = match work with Saga run -> run completed
                match result with
                | Error error -> return Error error
                | Ok value ->
                    let following = next value
                    return! match following with Saga run -> run completed
            })

    member _.Combine(first: Saga<unit, 'e>, rest: Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun completed ->
            async {
                let! result = match first with Saga run -> run completed
                match result with
                | Error error -> return Error error
                | Ok () -> return! match rest with Saga run -> run completed
            })

    member _.While(condition: unit -> bool, body: Saga<unit, 'e>) : Saga<unit, 'e> =
        Saga(fun completed ->
            async {
                let mutable running = true
                let mutable failure = None

                while running && Option.isNone failure do
                    if condition () then
                        let! result = match body with Saga run -> run completed
                        match result with
                        | Ok () -> ()
                        | Error error ->
                            failure <- Some error
                            running <- false
                    else
                        running <- false

                match failure with
                | Some error -> return Error error
                | None -> return Ok ()
            })

    member _.For(items: seq<'a>, body: 'a -> Saga<unit, 'e>) : Saga<unit, 'e> =
        Saga(fun completed ->
            async {
                use enumerator = items.GetEnumerator()
                let mutable running = true
                let mutable failure = None

                while running && Option.isNone failure do
                    if enumerator.MoveNext() then
                        let work = body enumerator.Current
                        let! result = match work with Saga run -> run completed
                        match result with
                        | Ok () -> ()
                        | Error error ->
                            failure <- Some error
                            running <- false
                    else
                        running <- false

                match failure with
                | Some error -> return Error error
                | None -> return Ok ()
            })

    member _.TryWith(body: Saga<'a, 'e>, handler: exn -> Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun completed ->
            async {
                let checkpoint = completed.Count
                try
                    return! match body with Saga run -> run completed
                with error ->
                    do! SagaImplementation.undoFrom completed checkpoint
                    let recovery = handler error
                    return! match recovery with Saga run -> run completed
            })

let saga = SagaBuilder()

module Saga =
    /// Runs a fresh instance of the saga.  The undo stack belongs to one
    /// start of the returned Async, not to the saga value itself.
    let run (work: Saga<'a, 'e>) : Async<Result<'a, 'e>> =
        async {
            let completed = ResizeArray<Async<unit>>()
            try
                let! result = match work with Saga run -> run completed
                match result with
                | Ok _ -> return result
                | Error _ ->
                    do! SagaImplementation.undoAll completed
                    return result
            with error ->
                do! SagaImplementation.undoAll completed
                ExceptionDispatchInfo.Capture(error).Throw()
                return Unchecked.defaultof<Result<'a, 'e>>
        }
