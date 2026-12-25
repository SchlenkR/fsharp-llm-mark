module Solution

open System.Collections.Generic

type Context =
    {
        mutable Counter: int
        Memories: Dictionary<int, obj>
    }

type Flow<'In, 'Out> = Context -> 'In -> 'Out

type FlowBuilder() =
    member _.Bind(flow: Flow<'Input, 'A>, f: 'A -> Flow<'Input, 'B>) : Flow<'Input, 'B> =
        fun ctx input ->
            ctx.Counter <- ctx.Counter + 1
            let a = flow ctx input
            let nextFlow = f a
            nextFlow ctx input

    member _.Return(value: 'A) : Flow<'Input, 'A> =
        fun _ctx _input -> value

    member _.ReturnFrom(flow: Flow<'Input, 'A>) : Flow<'Input, 'A> = flow

let flow = FlowBuilder()

let input = fun _ctx x -> x

let previous<'Value, 'Input> (start: 'Value) (value: 'Value) : Flow<'Input, 'Value> =
    fun ctx _input ->
        let id = ctx.Counter

        match ctx.Memories.TryGetValue(id) with
        | true, previousValue ->
            ctx.Memories.[id] <- box value
            unbox<'Value> previousValue
        | false, _ ->
            ctx.Memories.[id] <- box value
            start

let scan<'State, 'Value, 'Input> (folder: 'State -> 'Value -> 'State) (start: 'State) (value: 'Value) : Flow<'Input, 'State> =
    fun ctx _input ->
        let id = ctx.Counter

        match ctx.Memories.TryGetValue(id) with
        | true, stateValue ->
            let newState = folder (unbox<'State> stateValue) value
            ctx.Memories.[id] <- box newState
            newState
        | false, _ ->
            let newState = folder start value
            ctx.Memories.[id] <- box newState
            newState

let run<'Input, 'Output> (flow: Flow<'Input, 'Output>) (inputs: 'Input list) : 'Output list =
    let ctx =
        {
            Counter = 0
            Memories = Dictionary<int, obj>()
        }

    inputs
    |> List.map (fun input ->
        ctx.Counter <- 0
        flow ctx input)
