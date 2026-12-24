module Solution

type private Res<'a, 'e> =
    | Ok of 'a
    | Err of 'e
    | Exn of exn

type Saga<'a, 'e> =
    Saga of (Async<unit> list -> Async<Res<'a, 'e> * Async<unit> list>)

let private runInternal (Saga f) stack = f stack

let private unwind (undos: Async<unit> list) : Async<unit> =
    async {
        for undo in undos do
            do! undo
    }

let step (action: Async<Result<'a, 'e>>) (undo: 'a -> Async<unit>) : Saga<'a, 'e> =
    Saga (fun stack ->
        async {
            try
                let! r = action
                match r with
                | Ok a -> return (Ok a, undo a :: stack)
                | Error e -> return (Err e, stack)
            with ex ->
                return (Exn ex, stack)
        })

type private SagaBuilder() =
    member _.Bind(Saga f, k: 'a -> Saga<'b, 'e>) : Saga<'b, 'e> =
        Saga (fun stack ->
            async {
                let! (r, s') = f stack
                match r with
                | Ok a -> return! runInternal (k a) s'
                | _ -> return (r, s')
            })

    member _.Return(x: 'a) : Saga<'a, 'e> =
        Saga (fun stack -> async { return (Ok x, stack) })

    member _.ReturnFrom(saga: Saga<'a, 'e>) : Saga<'a, 'e> = saga

    member _.Delay(f: unit -> Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga (fun stack -> runInternal (f ()) stack)

    member _.Zero() : Saga<unit, 'e> =
        Saga (fun stack -> async { return (Ok (), stack) })

    member _.Combine(first: Saga<unit, 'e>, second: Saga<unit, 'e>) : Saga<unit, 'e> =
        Saga (fun stack ->
            async {
                let! (r, s') = runInternal first stack
                match r with
                | Ok () -> return! runInternal second s'
                | _ -> return (r, s')
            })

    member _.If(condition: bool, trueBranch: unit -> Saga<unit, 'e>) : Saga<unit, 'e> =
        Saga (fun stack ->
            if condition then
                runInternal (trueBranch ()) stack
            else
                async { return (Ok (), stack) })

    member _.If(condition: bool, trueBranch: unit -> Saga<unit, 'e>, falseBranch: unit -> Saga<unit, 'e>) : Saga<unit, 'e> =
        Saga (fun stack ->
            if condition then
                runInternal (trueBranch ()) stack
            else
                runInternal (falseBranch ()) stack)

    member _.For(sequence: seq<'T>, body: 'T -> Saga<unit, 'e>) : Saga<unit, 'e> =
        Saga (fun stack ->
            async {
                let mutable s = stack
                let mutable final: Res<unit, 'e> = Ok ()
                let mutable cont = true
                use enumerator = sequence.GetEnumerator()
                while cont && enumerator.MoveNext() do
                    let! (r, s') = runInternal (body enumerator.Current) s
                    s <- s'
                    match r with
                    | Ok () -> ()
                    | _ ->
                        cont <- false
                        final <- r
                return (final, s)
            })

    member _.While(condition: unit -> bool, body: unit -> Saga<unit, 'e>) : Saga<unit, 'e> =
        Saga (fun stack ->
            async {
                let mutable s = stack
                let mutable final: Res<unit, 'e> = Ok ()
                let mutable cont = true
                while cont && condition () do
                    let! (r, s') = runInternal (body ()) s
                    s <- s'
                    match r with
                    | Ok () -> ()
                    | _ ->
                        cont <- false
                        final <- r
                return (final, s)
            })

    member _.TryWith(body: Saga<'a, 'e>, handler: exn -> Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga (fun stack ->
            async {
                let! (r, s') = runInternal body stack
                match r with
                | Exn ex ->
                    let deltaCount = List.length s' - List.length stack
                    let delta = List.take deltaCount s'
                    do! unwind delta
                    return! runInternal (handler ex) stack
                | _ -> return (r, s')
            })

let saga = SagaBuilder()

module Saga =
    let run (saga: Saga<'a, 'e>) : Async<Result<'a, 'e>> =
        async {
            let! (r, s) = runInternal saga []
            match r with
            | Ok a -> return Ok a
            | Err e ->
                do! unwind s
                return Error e
            | Exn ex ->
                do! unwind s
                return raise ex
        }
