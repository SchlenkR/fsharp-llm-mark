module Solution

open System.Collections.Generic

type Undos = Stack<unit -> Async<unit>>

type Step<'a, 'e> = private {
    Action: Async<Result<'a, 'e>>
    Undo: 'a -> Async<unit>
}

type Work<'e, 'a> = private Work of (Undos -> Async<Result<'a, 'e>>)

let private start undos (Work work) = work undos

let private undoDownTo count (undos: Undos) =
    async {
        while undos.Count > count do
            let undo = undos.Pop()
            do! undo ()
    }

let private ofStep step =
    Work (fun undos ->
        async {
            let! result = step.Action
            result |> Result.iter (fun value -> undos.Push(fun () -> step.Undo value))
            return result
        })

let step action undo = { Action = action; Undo = undo }

type SagaBuilder() =
    member _.Return value = Work (fun _ -> async.Return (Ok value))
    member _.ReturnFrom(work: Work<'e, 'a>) = work
    member _.ReturnFrom(step: Step<'a, 'e>) = ofStep step
    member this.Zero() = this.Return ()
    member _.Delay(create: unit -> Work<'e, 'a>) = Work (fun undos -> start undos (create ()))

    member _.Bind(work: Work<'e, 'a>, next: 'a -> Work<'e, 'b>) : Work<'e, 'b> =
        Work (fun undos ->
            async {
                match! start undos work with
                | Ok value -> return! start undos (next value)
                | Error error -> return Error error
            })

    member this.Bind(step: Step<'a, 'e>, next: 'a -> Work<'e, 'b>) : Work<'e, 'b> = this.Bind(ofStep step, next)
    member this.Combine(first: Work<'e, unit>, second: Work<'e, 'a>) : Work<'e, 'a> = this.Bind(first, fun () -> second)

    member this.For(items: 'item seq, body: 'item -> Work<'e, unit>) : Work<'e, unit> =
        Work (fun undos ->
            async {
                use items = items.GetEnumerator()

                let rec next () : Work<'e, unit> =
                    if items.MoveNext() then this.Bind(body items.Current, next) else this.Zero ()

                return! start undos (next ())
            })

    member _.TryWith(body: Work<'e, 'a>, handler: exn -> Work<'e, 'a>) =
        Work (fun undos ->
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
            let undos = Undos()
            let! result = start undos (saga.TryWith(work, raise))

            if result.IsError then
                do! undoDownTo 0 undos

            return result
        }
