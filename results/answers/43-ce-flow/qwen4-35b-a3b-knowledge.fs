module Solution

open System.Collections.Generic

type private Ctx() =
    let mutable currentInput: obj = null
    let mutable counter = 0
    let memories = Dictionary<int, obj>()

    member _.SetInput(value: obj) = currentInput <- value

    member _.GetInput() = currentInput

    member _.ResetStep() = counter <- 0

    member _.Allocate() =
        let key = counter
        counter <- counter + 1
        key

    member _.Memories = memories

type Flow<'T> =
    | Flow of (obj -> 'T)

let private eval (flow: Flow<'T>) (ctx: Ctx) : 'T =
    let (Flow run) = flow
    run (ctx :> obj)

type FlowBuilder() =
    member _.Return(value: 'T) : Flow<'T> =
        Flow(fun _ -> value)

    member _.Bind(flow: Flow<'T>, binder: 'T -> Flow<'U>) : Flow<'U> =
        Flow(fun state ->
            let ctx = unbox<Ctx> state
            let value = eval flow ctx
            eval (binder value) ctx)

    member _.Zero() : Flow<unit> =
        Flow(fun _ -> ())

let flow = FlowBuilder()

let input: Flow<'T> =
    Flow(fun state ->
        let ctx = unbox<Ctx> state
        unbox<'T> (ctx.GetInput()))

let previous (start: 'T) (value: 'U) : Flow<'T> =
    Flow(fun state ->
        let ctx = unbox<Ctx> state
        let key = ctx.Allocate()
        let memories = ctx.Memories
        if memories.ContainsKey key then
            let existing = memories.[key]
            memories.[key] <- box value
            unbox<'T> existing
        else
            memories.[key] <- box value
            start)

let scan (folder: 'TState -> 'TValue -> 'TState) (start: 'TState) (value: 'TValue) : Flow<'TState> =
    Flow(fun state ->
        let ctx = unbox<Ctx> state
        let key = ctx.Allocate()
        let memories = ctx.Memories
        let current =
            if memories.ContainsKey key then
                unbox<'TState> memories.[key]
            else
                start
        let updated = folder current value
        memories.[key] <- box updated
        updated)

let run (source: Flow<'Output>) (inputs: 'Input list) : 'Output list =
    let ctx = Ctx()
    inputs
    |> List.map(fun value ->
        ctx.ResetStep()
        ctx.SetInput(box value)
        eval source ctx)
