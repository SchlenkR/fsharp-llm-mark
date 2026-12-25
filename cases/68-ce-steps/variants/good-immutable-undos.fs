module Solution

type Undo = unit -> Async<unit>

type Outcome<'a, 'e> =
    | Succeeded of 'a
    | Failed of 'e
    | Threw of exn

/// Gets the undos of the steps before it, the latest first, and returns them with its own in front.
type Saga<'a, 'e> = private Saga of (Undo list -> Async<Outcome<'a, 'e> * Undo list>)

let private start (Saga work) undos = work undos

let private undoAll (undos: Undo list) =
    async {
        for undo in undos do
            do! undo ()
    }

/// Exceptions become an outcome, so the undos are not lost.
let private guard undos work =
    async {
        try
            return! work ()
        with error ->
            return Threw error, undos
    }

let step (action: Async<Result<'a, 'e>>) (undo: 'a -> Async<unit>) =
    Saga (fun undos ->
        guard undos (fun () ->
            async {
                match! action with
                | Ok value -> return Succeeded value, (fun () -> undo value) :: undos
                | Error error -> return Failed error, undos
            }))

type SagaBuilder() =
    member _.Return value = Saga (fun undos -> async.Return (Succeeded value, undos))
    member _.ReturnFrom(work: Saga<'a, 'e>) = work
    member this.Zero() = this.Return ()
    member _.Delay(create: unit -> Saga<'a, 'e>) = Saga (fun undos -> guard undos (fun () -> start (create ()) undos))

    member this.Bind(work: Saga<'a, 'e>, next: 'a -> Saga<'b, 'e>) =
        Saga (fun undos ->
            async {
                match! start work undos with
                | Succeeded value, undos -> return! start (this.Delay(fun () -> next value)) undos
                | Failed error, undos -> return Failed error, undos
                | Threw error, undos -> return Threw error, undos
            })

    member this.Combine(first: Saga<unit, 'e>, second: Saga<'a, 'e>) = this.Bind(first, fun () -> second)

    member this.For(items: 'item seq, body: 'item -> Saga<unit, 'e>) =
        Saga (fun undos ->
            guard undos (fun () ->
                async {
                    use items = items.GetEnumerator()

                    let rec next () =
                        if items.MoveNext() then this.Bind(body items.Current, next) else this.Zero ()

                    return! start (this.Delay next) undos
                }))

    member this.TryWith(body: Saga<'a, 'e>, handler: exn -> Saga<'a, 'e>) =
        Saga (fun undos ->
            async {
                match! start body [] with
                | Threw error, inside ->
                    do! undoAll inside
                    return! start (this.Delay(fun () -> handler error)) undos
                | outcome, inside -> return outcome, inside @ undos
            })

let saga = SagaBuilder()

module Saga =
    let run work =
        async {
            match! start work [] with
            | Succeeded value, _ -> return Ok value
            | Failed error, undos ->
                do! undoAll undos
                return Error error
            | Threw error, undos ->
                do! undoAll undos
                return raise error
        }
