module Solution

open System

type Saga<'a, 'e> =
    internal SA of (ResizeArray<unit -> Async<unit>> -> Async<Result<'a, 'e>>)

let private runS stack (SA f) = f stack

let private undoTo (stack: ResizeArray<unit -> Async<unit>>) marker =
    async {
        for i = stack.Count - 1 downto marker do
            do! stack[i] ()
        if stack.Count > marker then
            stack.RemoveRange(marker, stack.Count - marker)
    }

let step (action: Async<Result<'a, 'e>>) (undo: 'a -> Async<unit>) : Saga<'a, 'e> =
    SA (fun stack ->
        async {
            let! r = action
            match r with
            | Ok v ->
                stack.Add(fun () -> undo v)
                return Ok v
            | Error e -> return Error e
        })

type SagaBuilder() =
    member _.Return(v: 'a) : Saga<'a, 'e> = SA (fun _ -> async.Return(Ok v))

    member _.ReturnFrom(s: Saga<'a, 'e>) : Saga<'a, 'e> = s

    member _.Zero() : Saga<unit, 'e> = SA (fun _ -> async.Return(Ok ()))

    member _.Bind(s: Saga<'a, 'e>, f: 'a -> Saga<'b, 'e>) : Saga<'b, 'e> =
        SA (fun stack ->
            async {
                let! r = runS stack s
                match r with
                | Ok v -> return! runS stack (f v)
                | Error e -> return Error e
            })

    member _.BindReturn(s: Saga<'a, 'e>, f: 'a -> 'b) : Saga<'b, 'e> =
        SA (fun stack ->
            async {
                let! r = runS stack s
                match r with
                | Ok v -> return Ok (f v)
                | Error e -> return Error e
            })

    member _.Delay(f: unit -> Saga<'a, 'e>) : Saga<'a, 'e> =
        SA (fun stack -> runS stack (f ()))

    member _.Combine(a: Saga<unit, 'e>, b: Saga<'b, 'e>) : Saga<'b, 'e> =
        SA (fun stack ->
            async {
                let! r = runS stack a
                match r with
                | Ok () -> return! runS stack b
                | Error e -> return Error e
            })

    member _.While(guard: unit -> bool, body: Saga<unit, 'e>) : Saga<unit, 'e> =
        SA (fun stack ->
            async {
                let mutable go = true
                let mutable err = None
                while go do
                    if guard () then
                        let! r = runS stack body
                        match r with
                        | Ok () -> ()
                        | Error e ->
                            err <- Some e
                            go <- false
                    else
                        go <- false
                return
                    match err with
                    | Some e -> Error e
                    | None -> Ok ()
            })

    member _.For(items: seq<'a>, body: 'a -> Saga<unit, 'e>) : Saga<unit, 'e> =
        SA (fun stack ->
            async {
                use e = items.GetEnumerator()
                let mutable go = true
                let mutable err = None
                while go && e.MoveNext() do
                    let! r = runS stack (body e.Current)
                    match r with
                    | Ok () -> ()
                    | Error ex ->
                        err <- Some ex
                        go <- false
                return
                    match err with
                    | Some ex -> Error ex
                    | None -> Ok ()
            })

    member _.TryWith(body: Saga<'a, 'e>, handler: exn -> Saga<'a, 'e>) : Saga<'a, 'e> =
        SA (fun stack ->
            async {
                let marker = stack.Count
                let! r = Async.Catch(runS stack body)
                match r with
                | Choice1Of2 res -> return res
                | Choice2Of2 ex ->
                    do! undoTo stack marker
                    return! runS stack (handler ex)
            })

    member _.TryFinally(body: Saga<'a, 'e>, compensation: unit -> unit) : Saga<'a, 'e> =
        SA (fun stack ->
            async {
                let! r = Async.Catch(runS stack body)
                do compensation ()
                match r with
                | Choice1Of2 res -> return res
                | Choice2Of2 ex -> return (raise ex)
            })

    member _.Using(resource: 'r when 'r :> IDisposable, f: 'r -> Saga<'a, 'e>) : Saga<'a, 'e> =
        SA (fun stack ->
            async {
                use r = resource
                return! runS stack (f r)
            })

    member _.Run(s: Saga<'a, 'e>) : Saga<'a, 'e> = s

let saga = SagaBuilder()

module Saga =
    let run (s: Saga<'a, 'e>) : Async<Result<'a, 'e>> =
        let (SA f) = s
        async {
            let stack = ResizeArray<unit -> Async<unit>>()
            let! r = Async.Catch(f stack)
            match r with
            | Choice1Of2 (Ok v) -> return Ok v
            | Choice1Of2 (Error e) ->
                do! undoTo stack 0
                return Error e
            | Choice2Of2 ex ->
                do! undoTo stack 0
                return (raise ex)
        }
