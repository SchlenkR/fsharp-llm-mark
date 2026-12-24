module Solution

open System.Collections.Generic
open System.Runtime.ExceptionServices

[<NoEquality; NoComparison>]
type internal Node<'e> =
    | Pure of obj
    | Step of Async<Result<obj, 'e>> * (obj -> Async<unit>)
    | Bind of Node<'e> * (obj -> Node<'e>)
    | Delay of (unit -> Node<'e>)
    | For of seq<obj> * (obj -> Node<'e>)
    | While of (unit -> bool) * Node<'e>
    | TryWith of Node<'e> * (exn -> Node<'e>)

[<NoEquality; NoComparison>]
type internal Frame<'e> =
    | BindFrame of (obj -> Node<'e>)
    | TryFrame of int * (exn -> Node<'e>)
    | ForFrame of IEnumerator<obj> * (obj -> Node<'e>)
    | WhileFrame of (unit -> bool) * Node<'e>

[<NoEquality; NoComparison>]
type Saga<'a, 'e> = internal { Node: Node<'e> }

let step (action: Async<Result<'a, 'e>>) (undo: 'a -> Async<unit>) : Saga<'a, 'e> =
    let actionObj : Async<Result<obj, 'e>> =
        async {
            let! result = action
            return
                match result with
                | Ok value -> Ok (box value)
                | Error error -> Error error
        }
    { Node = Node.Step (actionObj, fun value -> undo (unbox<'a> value)) }

type SagaBuilder() =
    member _.Return(value: 'a) : Saga<'a, 'e> =
        { Node = Node.Pure (box value) }

    member _.ReturnFrom(work: Saga<'a, 'e>) : Saga<'a, 'e> =
        work

    member _.Bind(work: Saga<'a, 'e>, f: 'a -> Saga<'b, 'e>) : Saga<'b, 'e> =
        { Node = Node.Bind (work.Node, fun value -> (f (unbox<'a> value)).Node) }

    member _.Zero() : Saga<unit, 'e> =
        { Node = Node.Pure (box ()) }

    member _.Combine(first: Saga<unit, 'e>, second: Saga<'a, 'e>) : Saga<'a, 'e> =
        { Node = Node.Bind (first.Node, fun _ -> second.Node) }

    member _.Delay(f: unit -> Saga<'a, 'e>) : Saga<'a, 'e> =
        { Node = Node.Delay (fun () -> (f ()).Node) }

    member _.Run(work: Saga<'a, 'e>) : Saga<'a, 'e> =
        work

    member _.For(source: seq<'a>, body: 'a -> Saga<'b, 'e>) : Saga<unit, 'e> =
        { Node = Node.For (source |> Seq.map box, fun value -> (body (unbox<'a> value)).Node) }

    member _.While(guard: unit -> bool, body: Saga<'b, 'e>) : Saga<unit, 'e> =
        { Node = Node.While (guard, body.Node) }

    member _.TryWith(body: Saga<'a, 'e>, handler: exn -> Saga<'a, 'e>) : Saga<'a, 'e> =
        { Node = Node.TryWith (body.Node, fun ex -> (handler ex).Node) }

let saga = SagaBuilder()

module Saga =
    let run (work: Saga<'a, 'e>) : Async<Result<'a, 'e>> =
        async {
            let frames = ResizeArray<Frame<'e>>()
            let undos = ResizeArray<(obj -> Async<unit>)>()

            let safeDispose (en: IEnumerator<obj>) =
                try en.Dispose() with _ -> ()

            let disposeFramesFrom index =
                for i in (frames.Count - 1) downto index do
                    match frames.[i] with
                    | ForFrame (en, _) -> safeDispose en
                    | _ -> ()
                if index < frames.Count then
                    frames.RemoveRange(index, frames.Count - index)

            let undoDownTo marker =
                async {
                    while undos.Count > marker do
                        let i = undos.Count - 1
                        let undo = undos.[i]
                        undos.RemoveAt(i)
                        do! undo ()
                }

            let rec forceDelay (node: Node<'e>) : Node<'e> =
                match node with
                | Node.Delay f -> forceDelay (f ())
                | other -> other

            let mutable current : Node<'e> = work.Node
            let mutable hasValue = false
            let mutable value : obj = null
            let mutable finished = false
            let mutable outcome : Choice<Result<obj, 'e>, exn> option = None

            let finishError (error: 'e) =
                async {
                    disposeFramesFrom 0
                    do! undoDownTo 0
                    outcome <- Some (Choice1Of2 (Error error))
                    finished <- true
                }

            let handleException (ex: exn) =
                async {
                    let mutable i = frames.Count - 1
                    let mutable found = -1
                    while found < 0 && i >= 0 do
                        match frames.[i] with
                        | TryFrame _ -> found <- i
                        | _ -> i <- i - 1

                    if found < 0 then
                        disposeFramesFrom 0
                        do! undoDownTo 0
                        outcome <- Some (Choice2Of2 ex)
                        finished <- true
                    else
                        let marker, handler =
                            match frames.[found] with
                            | TryFrame (m, h) -> m, h
                            | _ -> failwith "unreachable"

                        disposeFramesFrom (found + 1)
                        do! undoDownTo marker
                        frames.RemoveAt(found)

                        let mutable handlerNode : Node<'e> option = None
                        let mutable handlerException : exn option = None
                        try
                            ExceptionDispatchInfo.Capture(ex).Throw()
                        with caught ->
                            try
                                handlerNode <- Some (forceDelay (handler caught))
                            with handlerEx ->
                                handlerException <- Some handlerEx

                        match handlerException with
                        | Some ex2 ->
                            current <-
                                Node.Delay (fun () ->
                                    ExceptionDispatchInfo.Capture(ex2).Throw()
                                    Unchecked.defaultof<Node<'e>>)
                            hasValue <- false
                        | None ->
                            match handlerNode with
                            | Some node ->
                                current <- node
                                hasValue <- false
                            | None ->
                                current <-
                                    Node.Delay (fun () ->
                                        ExceptionDispatchInfo.Capture(ex).Throw()
                                        Unchecked.defaultof<Node<'e>>)
                                hasValue <- false
                }

            let advanceFor (en: IEnumerator<obj>) (body: obj -> Node<'e>) =
                let mutable frameAdded = false
                let mutable disposeStarted = false
                try
                    if en.MoveNext() then
                        let item = en.Current
                        let next = body item
                        frames.Add (ForFrame (en, body))
                        frameAdded <- true
                        current <- next
                        hasValue <- false
                    else
                        disposeStarted <- true
                        en.Dispose()
                        hasValue <- true
                        value <- box ()
                with ex ->
                    if not frameAdded && not disposeStarted then
                        safeDispose en
                    raise ex

            while not finished do
                try
                    if hasValue then
                        if frames.Count = 0 then
                            outcome <- Some (Choice1Of2 (Ok value))
                            finished <- true
                        else
                            let top = frames.Count - 1
                            match frames.[top] with
                            | BindFrame k ->
                                frames.RemoveAt(top)
                                current <- k value
                                hasValue <- false
                            | TryFrame _ ->
                                frames.RemoveAt(top)
                            | ForFrame (en, body) ->
                                frames.RemoveAt(top)
                                advanceFor en body
                            | WhileFrame (guard, body) ->
                                frames.RemoveAt(top)
                                current <- Node.While (guard, body)
                                hasValue <- false
                    else
                        match current with
                        | Pure v ->
                            value <- v
                            hasValue <- true
                        | Bind (first, k) ->
                            frames.Add (BindFrame k)
                            current <- first
                        | Delay f ->
                            current <- f ()
                        | Step (action, undo) ->
                            let! result = action
                            match result with
                            | Ok v ->
                                undos.Add (fun () -> undo v)
                                value <- v
                                hasValue <- true
                            | Error e ->
                                do! finishError e
                        | For (source, body) ->
                            let en = source.GetEnumerator()
                            advanceFor en body
                        | While (guard, body) ->
                            if guard () then
                                frames.Add (WhileFrame (guard, body))
                                current <- body
                                hasValue <- false
                            else
                                value <- box ()
                                hasValue <- true
                        | TryWith (body, handler) ->
                            frames.Add (TryFrame (undos.Count, handler))
                            current <- body
                with ex ->
                    do! handleException ex

            match outcome with
            | Some (Choice1Of2 (Ok result)) ->
                return Ok (unbox<'a> result)
            | Some (Choice1Of2 (Error error)) ->
                return Error error
            | Some (Choice2Of2 ex) ->
                ExceptionDispatchInfo.Capture(ex).Throw()
                return Unchecked.defaultof<Result<'a, 'e>>
            | None ->
                return failwith "unreachable"
        }
