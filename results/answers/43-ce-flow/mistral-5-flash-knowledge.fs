module Solution

open System.Collections.Generic

type FlowContext() =
    member val Memory = Dictionary<int, obj>() with get
    member val NextId = 0 with get, set
    member val CurrentLine = -1 with get, set

type Flow<'Input, 'Output> =
    | Flow of (FlowContext -> 'Input -> 'Output)

let input : Flow<'Input, 'Input> =
    Flow(fun _ value -> value)

let previous (start: 'Value) (value: 'Value) : Flow<'Input, 'Value> =
    Flow(fun context _ ->
        let line = context.CurrentLine
        let result =
            match context.Memory.TryGetValue line with
            | true, stored -> unbox<'Value> stored
            | false, _ -> start
        context.Memory.[line] <- box value
        result)

let scan (folder: 'State -> 'Value -> 'State) (start: 'State) (value: 'Value) : Flow<'Input, 'State> =
    Flow(fun context _ ->
        let line = context.CurrentLine
        let state =
            match context.Memory.TryGetValue line with
            | true, stored -> folder (unbox<'State> stored) value
            | false, _ -> folder start value
        context.Memory.[line] <- box state
        state)

type FlowBuilder() =
    member _.Bind(
        source: Flow<'Input, 'Output>,
        continuation: 'Output -> Flow<'Input, 'Result>
    ) : Flow<'Input, 'Result> =
        Flow(fun context inputValue ->
            let line = context.NextId
            context.NextId <- line + 1

            let parentLine = context.CurrentLine
            context.CurrentLine <- line

            let output =
                try
                    let (Flow step) = source
                    step context inputValue
                finally
                    context.CurrentLine <- parentLine

            let (Flow next) = continuation output
            next context inputValue)

    member _.Return(value: 'Output) : Flow<'Input, 'Output> =
        Flow(fun _ _ -> value)

let flow = FlowBuilder()

let run (Flow step) inputs =
    let context = FlowContext()
    inputs
    |> List.map (fun value ->
        context.NextId <- 0
        context.CurrentLine <- -1
        step context value)
