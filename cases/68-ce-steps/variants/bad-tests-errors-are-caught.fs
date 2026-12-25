module Solution

open System.Collections.Generic

exception private Stopped of obj

/// Pushes the undo of each completed step, so it is still known after an exception.
type Saga<'a, 'e> = private Saga of (Stack<unit -> Async<unit>> -> Async<Result<'a, 'e>>)

let private start undos (Saga work) = work undos

let private undoDownTo count (undos: Stack<unit -> Async<unit>>) =
    async {
        while undos.Count > count do
            let undo = undos.Pop()
            do! undo ()
    }

let step (action: Async<Result<'a, 'e>>) (undo: 'a -> Async<unit>) =
    Saga (fun undos ->
        async {
            let! result = action

            match result with
            | Ok value ->
                undos.Push(fun () -> undo value)
                return result
            | Error error -> return raise (Stopped error)
        })

type SagaBuilder() =
    member _.Return value = Saga (fun _ -> async.Return (Ok value))
    member _.ReturnFrom(work: Saga<'a, 'e>) = work
    member this.Zero() = this.Return ()
    member _.Delay(create: unit -> Saga<'a, 'e>) = Saga (fun undos -> start undos (create ()))

    member _.Bind(work: Saga<'a, 'e>, next: 'a -> Saga<'b, 'e>) =
        Saga (fun undos ->
            async {
                match! start undos work with
                | Ok value -> return! start undos (next value)
                | Error error -> return Error error
            })

    member this.Combine(first: Saga<unit, 'e>, second: Saga<'a, 'e>) = this.Bind(first, fun () -> second)

    member this.For(items: 'item seq, body: 'item -> Saga<unit, 'e>) =
        Saga (fun undos ->
            async {
                use items = items.GetEnumerator()

                let rec next () =
                    if items.MoveNext() then this.Bind(body items.Current, next) else this.Zero ()

                return! start undos (next ())
            })

    member _.TryWith(body: Saga<'a, 'e>, handler: exn -> Saga<'a, 'e>) =
        Saga (fun undos ->
            async {
                let before = undos.Count

                try
                    return! start undos body
                with error ->
                    do! undoDownTo before undos
                    return! start undos (handler error)
            })

let saga = SagaBuilder()

module Saga =
    let run work =
        async {
            let undos = Stack()

            let failed error =
                match error with
                | Stopped error -> Saga (fun _ -> async.Return (Error (unbox error)))
                | error -> raise error

            let! result = start undos (saga.TryWith(work, failed))

            if result.IsError then
                do! undoDownTo 0 undos

            return result
        }
