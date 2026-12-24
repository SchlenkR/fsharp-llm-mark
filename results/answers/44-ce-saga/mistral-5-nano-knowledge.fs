module Solution

open System.Collections

type internal ActionNode =
    { Action: Async<Result<obj, obj>>
      Undo: obj -> Async<unit> }

type internal Node =
    | NReturn of obj
    | NAction of ActionNode
    | NBind of Node * (obj -> Node)
    | NSequence of Node * Node
    | NDelay of (unit -> Node)
    | NFor of IEnumerable * (obj -> Node)
    | NWhile of (unit -> bool) * Node
    | NTry of Node * (exn -> Node)

type internal UndoEntry =
    { RunUndo: unit -> Async<unit> }

type internal Frame =
    | FBind of (obj -> Node)
    | FSequence of Node
    | FFor of IEnumerator * (obj -> Node)
    | FWhile of (unit -> bool) * Node
    | FTry of (exn -> Node) * int

type internal RunOutcome =
    | RunSuccess of obj
    | RunError of obj
    | RunException of exn

type SagaWork<'a, 'e> internal (node: Node) =
    member internal _.Node = node

type SagaBuilder() =
    member _.Delay(f: unit -> SagaWork<'a, 'e>) : SagaWork<'a, 'e> =
        SagaWork(
            NDelay(fun () ->
                let work = f ()
                work.Node))

    member _.Run(work: SagaWork<'a, 'e>) : SagaWork<'a, 'e> =
        work

    member _.Return(value: 'a) : SagaWork<'a, 'e> =
        SagaWork(NReturn(box value))

    member _.ReturnFrom(work: SagaWork<'a, 'e>) : SagaWork<'a, 'e> =
        work

    member _.Bind(work: SagaWork<'a, 'e>, f: 'a -> SagaWork<'b, 'e>) : SagaWork<'b, 'e> =
        SagaWork(
            NBind(
                work.Node,
                fun value ->
                    let next = f (unbox<'a> value)
                    next.Node))

    member _.Zero() : SagaWork<unit, 'e> =
        SagaWork(NReturn(box ()))

    member _.Combine(first: SagaWork<unit, 'e>, second: SagaWork<'a, 'e>) : SagaWork<'a, 'e> =
        SagaWork(NSequence(first.Node, second.Node))

    member _.For(source: seq<'T>, f: 'T -> SagaWork<unit, 'e>) : SagaWork<unit, 'e> =
        let source' = source :> IEnumerable
        SagaWork(
            NFor(
                source',
                fun value ->
                    let next = f (unbox<'T> value)
                    next.Node))

    member _.While(guard: unit -> bool, body: SagaWork<unit, 'e>) : SagaWork<unit, 'e> =
        SagaWork(NWhile(guard, body.Node))

    member _.TryWith(body: SagaWork<'a, 'e>, handler: exn -> SagaWork<'a, 'e>) : SagaWork<'a, 'e> =
        SagaWork(
            NTry(
                body.Node,
                fun ex ->
                    let next = handler ex
                    next.Node))

let saga = SagaBuilder()

let step (action: Async<Result<'a, 'e>>) (undo: 'a -> Async<unit>) : SagaWork<'a, 'e> =
    let action' : Async<Result<obj, obj>> =
        async {
            let! result = action
            match result with
            | Ok value -> return Ok(box value)
            | Error error -> return Error(box error)
        }

    let actionNode =
        { Action = action'
          Undo = fun value -> undo (unbox<'a> value) }

    SagaWork(NAction actionNode)

let internal executeSaga (root: Node) : Async<RunOutcome> =
    let frames = ResizeArray<Frame>()
    let undoStack = ResizeArray<UndoEntry>()
    let mutable current = root
    let mutable evaluating = true
    let mutable resultValue: obj = null
    let mutable sinceYield = 0

    let disposeEnumerator (enumerator: IEnumerator) =
        enumerator.Dispose()

    let tryDisposeEnumerator (enumerator: IEnumerator) =
        try
            disposeEnumerator enumerator
        with _ ->
            ()

    let disposeFrames () =
        for frame in frames do
            match frame with
            | FFor(enumerator, _) -> tryDisposeEnumerator enumerator
            | _ -> ()
        frames.Clear()

    let rec undoTo target : Async<unit> =
        async {
            let mutable sinceUndoYield = 0
            let rec loop () : Async<unit> =
                async {
                    if undoStack.Count > target then
                        let index = undoStack.Count - 1
                        let entry = undoStack.[index]
                        undoStack.RemoveAt(index)
                        do! (entry.RunUndo())
                        sinceUndoYield <- sinceUndoYield + 1
                        if sinceUndoYield >= 256 then
                            sinceUndoYield <- 0
                            do! Async.SwitchToThreadPool()
                        return! loop()
                    else
                        return ()
                }
            return! loop()
        }

    let unwindForException (ex: exn) : int * (unit -> Node) option =
        let mutable handler: (unit -> Node) option = None
        let mutable target = 0
        let mutable found = false

        while frames.Count > 0 && not found do
            let index = frames.Count - 1
            let frame = frames.[index]
            frames.RemoveAt(index)

            match frame with
            | FTry(continuation, marker) ->
                target <- marker
                handler <- Some(fun () -> continuation ex)
                found <- true
            | FFor(enumerator, _) ->
                tryDisposeEnumerator enumerator
            | _ ->
                ()

        target, handler

    let rec execute () : Async<RunOutcome> =
        async {
            let mutable actionToRun: ActionNode option = None
            let mutable finalOutcome: RunOutcome option = None
            let mutable synchronousError: exn option = None

            try
                while actionToRun.IsNone && finalOutcome.IsNone do
                    if evaluating then
                        match current with
                        | NReturn value ->
                            resultValue <- value
                            evaluating <- false
                        | NAction action ->
                            actionToRun <- Some action
                        | NDelay thunk ->
                            current <- thunk()
                        | NBind(child, continuation) ->
                            frames.Add(FBind continuation)
                            current <- child
                        | NSequence(first, second) ->
                            frames.Add(FSequence second)
                            current <- first
                        | NFor(source, body) ->
                            let enumerator = source.GetEnumerator()
                            frames.Add(FFor(enumerator, body))
                            if enumerator.MoveNext() then
                                current <- body (enumerator.Current)
                            else
                                frames.RemoveAt(frames.Count - 1)
                                disposeEnumerator enumerator
                                resultValue <- box ()
                                evaluating <- false
                        | NWhile(guard, body) ->
                            frames.Add(FWhile(guard, body))
                            if guard() then
                                current <- body
                            else
                                frames.RemoveAt(frames.Count - 1)
                                resultValue <- box ()
                                evaluating <- false
                        | NTry(body, handler) ->
                            frames.Add(FTry(handler, undoStack.Count))
                            current <- body
                    else if frames.Count = 0 then
                        finalOutcome <- Some(RunSuccess resultValue)
                    else
                        let index = frames.Count - 1
                        match frames.[index] with
                        | FBind continuation ->
                            frames.RemoveAt(index)
                            current <- continuation resultValue
                            evaluating <- true
                        | FSequence next ->
                            frames.RemoveAt(index)
                            current <- next
                            evaluating <- true
                        | FFor(enumerator, body) ->
                            if enumerator.MoveNext() then
                                current <- body (enumerator.Current)
                                evaluating <- true
                            else
                                frames.RemoveAt(index)
                                disposeEnumerator enumerator
                                resultValue <- box ()
                                evaluating <- false
                        | FWhile(guard, body) ->
                            if guard() then
                                current <- body
                                evaluating <- true
                            else
                                frames.RemoveAt(index)
                                resultValue <- box ()
                                evaluating <- false
                        | FTry(_, _) ->
                            frames.RemoveAt(index)
            with ex ->
                synchronousError <- Some ex

            if synchronousError.IsSome then
                return! handleException synchronousError.Value
            elif actionToRun.IsSome then
                let action = actionToRun.Value
                let! caught = Async.Catch (action.Action)

                match caught with
                | Choice1Of2(Ok value) ->
                    undoStack.Add({ RunUndo = fun () -> action.Undo value })
                    resultValue <- value
                    evaluating <- false
                    sinceYield <- sinceYield + 1
                    if sinceYield >= 256 then
                        sinceYield <- 0
                        do! Async.SwitchToThreadPool()
                    return! execute()
                | Choice1Of2(Error error) ->
                    disposeFrames()
                    do! undoTo 0
                    return RunError error
                | Choice2Of2 ex ->
                    return! handleException ex
            else
                return Option.get finalOutcome
        }
    and handleException (ex: exn) : Async<RunOutcome> =
        async {
            let target, handler = unwindForException ex
            do! undoTo target

            match handler with
            | Some makeNode ->
                current <- NDelay makeNode
                evaluating <- true
                sinceYield <- sinceYield + 1
                if sinceYield >= 256 then
                    sinceYield <- 0
                    do! Async.SwitchToThreadPool()
                return! execute()
            | None ->
                return RunException ex
        }

    execute()

type Saga =
    static member run (work: SagaWork<'a, 'e>) : Async<Result<'a, 'e>> =
        async {
            let! outcome = executeSaga (work.Node)
            match outcome with
            | RunSuccess value -> return Ok(unbox<'a> value)
            | RunError error -> return Error(unbox<'e> error)
            | RunException ex -> raise ex
        }
