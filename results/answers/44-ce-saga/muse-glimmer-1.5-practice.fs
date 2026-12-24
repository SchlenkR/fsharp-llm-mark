module Solution

type Saga<'a, 'e> = ResizeArray<Async<unit>> -> Async<Result<'a, 'e>>

let private undoTo (stack: ResizeArray<Async<unit>>) (target: int) : Async<unit> =
    async {
        while stack.Count > target do
            let undo = stack.[stack.Count - 1]
            stack.RemoveAt(stack.Count - 1)
            do! undo
    }

let private undoAll (stack: ResizeArray<Async<unit>>) : Async<unit> = undoTo stack 0

let step (action: Async<Result<'a, 'e>>) (undo: 'a -> Async<unit>) : Saga<'a, 'e> =
    fun stack ->
        async {
            let! result = action
            match result with
            | Ok value ->
                stack.Add(undo value)
                return Ok value
            | Error error -> return Error error
        }

type SagaBuilder() =
    member _.Return(value: 'a) : Saga<'a, 'e> =
        fun _ -> async { return Ok value }

    member _.ReturnFrom(saga: Saga<'a, 'e>) : Saga<'a, 'e> = saga

    member _.Zero() : Saga<unit, 'e> =
        fun _ -> async { return Ok () }

    member _.Delay(body: unit -> Saga<'a, 'e>) : Saga<'a, 'e> =
        fun stack -> body () stack

    member _.Bind(first: Saga<'a, 'e>, next: 'a -> Saga<'b, 'e>) : Saga<'b, 'e> =
        fun stack ->
            async {
                let! result = first stack
                match result with
                | Ok value -> return! (next value) stack
                | Error error -> return Error error
            }

    member _.Combine(first: Saga<unit, 'e>, rest: Saga<'a, 'e>) : Saga<'a, 'e> =
        fun stack ->
            async {
                let! result = first stack
                match result with
                | Ok () -> return! rest stack
                | Error error -> return Error error
            }

    member _.For(items: seq<'a>, body: 'a -> Saga<unit, 'e>) : Saga<unit, 'e> =
        fun stack ->
            async {
                use enumerator = items.GetEnumerator()
                let mutable error: 'e option = None
                let mutable running = true
                while running && enumerator.MoveNext() do
                    let! result = body enumerator.Current stack
                    match result with
                    | Ok () -> ()
                    | Error e ->
                        error <- Some e
                        running <- false
                match error with
                | Some e -> return Error e
                | None -> return Ok ()
            }

    member _.While(condition: unit -> bool, body: Saga<unit, 'e>) : Saga<unit, 'e> =
        fun stack ->
            async {
                let mutable error: 'e option = None
                let mutable running = true
                while running && condition () do
                    let! result = body stack
                    match result with
                    | Ok () -> ()
                    | Error e ->
                        error <- Some e
                        running <- false
                match error with
                | Some e -> return Error e
                | None -> return Ok ()
            }

    member _.TryWith(body: Saga<'a, 'e>, handler: exn -> Saga<'a, 'e>) : Saga<'a, 'e> =
        fun stack ->
            async {
                let snapshot = stack.Count
                let! caught = Async.Catch(body stack)
                match caught with
                | Choice1Of2 result -> return result
                | Choice2Of2 exn ->
                    do! undoTo stack snapshot
                    let! result = (handler exn) stack
                    return result
            }

let saga = SagaBuilder()

module Saga =
    let run (work: Saga<'a, 'e>) : Async<Result<'a, 'e>> =
        async {
            let stack = ResizeArray<Async<unit>>()
            let! caught = Async.Catch(work stack)
            match caught with
            | Choice1Of2 (Ok value) -> return Ok value
            | Choice1Of2 (Error error) ->
                do! undoAll stack
                return Error error
            | Choice2Of2 exn ->
                do! undoAll stack
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(exn)
                return Error (failwith "unreachable")
        }
