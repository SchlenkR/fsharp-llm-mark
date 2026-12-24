module Solution

open System.Runtime.ExceptionServices

type Outcome<'value, 'error> =
    | Done of 'value
    | Failed of 'error
    | Thrown of exn

/// Runs with the undo work collected so far, the latest first, and returns it with its own added.
type Saga<'value, 'error> = private Saga of (Async<unit> list -> Async<Outcome<'value, 'error> * Async<unit> list>)

let step action undo =
    Saga (fun undone ->
        async {
            try
                match! action with
                | Ok value -> return Done value, async.Delay (fun () -> undo value) :: undone
                | Error error -> return Failed error, undone
            with error ->
                return Thrown error, undone
        })

let private start (Saga work) undone = work undone

let private undoAll (work: Async<unit> list) =
    async {
        for undo in List.rev work do
            do! undo
    }

/// The entries that have been added to earlier.
let private addedTo (earlier: Async<unit> list) (all: Async<unit> list) = List.take (all.Length - earlier.Length) all

type SagaBuilder() =
    member _.Return value = Saga (fun undone -> async.Return (Done value, undone))
    member _.ReturnFrom(work: Saga<'a, 'e>) = work
    member this.Zero() = this.Return ()

    member _.Delay(create: unit -> Saga<'a, 'e>) =
        Saga (fun undone ->
            async {
                try
                    return Ok (create ())
                with error ->
                    return Error error
            }
            |> fun created ->
                async {
                    match! created with
                    | Ok work -> return! start work undone
                    | Error error -> return Thrown error, undone
                })

    member this.Bind(work: Saga<'a, 'e>, next: 'a -> Saga<'b, 'e>) =
        Saga (fun undone ->
            async {
                match! start work undone with
                | Done value, undone -> return! start (this.Delay (fun () -> next value)) undone
                | Failed error, undone -> return Failed error, undone
                | Thrown error, undone -> return Thrown error, undone
            })

    member this.Combine(first: Saga<unit, 'e>, second: Saga<'a, 'e>) = this.Bind(first, fun () -> second)

    member this.While(condition, body: Saga<unit, 'e>) : Saga<unit, 'e> =
        this.Delay (fun () ->
            if condition () then this.Bind(body, fun () -> this.While(condition, body)) else this.Zero ())

    member this.Using(resource: 'r :> System.IDisposable, body: 'r -> Saga<'a, 'e>) =
        Saga (fun undone ->
            async {
                use resource = resource
                return! start (this.Delay (fun () -> body resource)) undone
            })

    member this.For(items: 'item seq, body: 'item -> Saga<unit, 'e>) =
        this.Delay (fun () ->
            this.Using(items.GetEnumerator(), fun items ->
                this.While(items.MoveNext, this.Delay (fun () -> body items.Current))))

    member this.TryWith(body: Saga<'a, 'e>, handler: exn -> Saga<'a, 'e>) =
        Saga (fun undone ->
            async {
                match! start body undone with
                | Thrown error, all ->
                    do! undoAll (addedTo undone all)
                    return! start (this.Delay (fun () -> handler error)) undone
                | other -> return other
            })

let saga = SagaBuilder()

module Saga =
    let run work =
        async {
            match! start work [] with
            | Done value, _ -> return Ok value
            | Failed error, undone ->
                do! undoAll undone
                return Error error
            | Thrown error, undone ->
                do! undoAll undone
                ExceptionDispatchInfo.Throw error
                return failwith "Unreachable"
        }
