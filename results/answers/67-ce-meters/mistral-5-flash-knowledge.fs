module Solution

open System.Collections.Generic

type internal FlowScope() =
    let lines = Dictionary<int, FlowScope>()

    member val NextLine = 0 with get, set
    member val HasValue = false with get, set
    member val Value: obj = null with get, set

    member _.GetLine(index: int) =
        match lines.TryGetValue(index) with
        | true, line -> line
        | _ ->
            let line = FlowScope()
            lines.Add(index, line)
            line

type internal FlowContext() =
    let root = FlowScope()

    member val Scope = root with get, set
    member val Line = root with get, set

    member this.BeginStep() =
        root.NextLine <- 0
        this.Scope <- root
        this.Line <- root

type Flow<'Input, 'Output> = obj -> 'Input -> 'Output

type FlowBuilder() =
    member _.Bind(source: Flow<'Input, 'Value>, continuation: 'Value -> Flow<'Input, 'Output>) : Flow<'Input, 'Output> =
        fun context input ->
            let context = context :?> FlowContext
            let parentScope = context.Scope
            let parentLine = context.Line

            let index = parentScope.NextLine
            parentScope.NextLine <- index + 1

            let line = parentScope.GetLine(index)
            line.NextLine <- 0

            context.Scope <- line
            context.Line <- line

            let value = source (box context) input

            context.Scope <- parentScope
            context.Line <- parentLine

            let next = continuation value
            next (box context) input

    member _.Return(value: 'Output) : Flow<'Input, 'Output> =
        fun _ _ -> value

    member _.ReturnFrom(source: Flow<'Input, 'Output>) : Flow<'Input, 'Output> =
        source

    member _.Zero() : Flow<'Input, unit> =
        fun _ _ -> ()

    member _.Delay(generator: unit -> Flow<'Input, 'Output>) : Flow<'Input, 'Output> =
        fun context input ->
            let next = generator()
            next context input

    member _.Run(source: Flow<'Input, 'Output>) : Flow<'Input, 'Output> =
        source

let flow = FlowBuilder()

let input = fun (_: obj) (value: 'Input) -> value

let previous (start: 'Value) (value: 'Value) =
    fun (context: obj) (_: 'Input) ->
        let line = (context :?> FlowContext).Line

        if line.HasValue then
            let before = unbox<'Value> line.Value
            line.Value <- box value
            before
        else
            line.HasValue <- true
            line.Value <- box value
            start

let scan (folder: 'State -> 'Value -> 'State) (start: 'State) (value: 'Value) =
    fun (context: obj) (_: 'Input) ->
        let line = (context :?> FlowContext).Line
        let state =
            if line.HasValue then
                unbox<'State> line.Value
            else
                start

        let newState = folder state value
        line.HasValue <- true
        line.Value <- box newState
        newState

let run (flow: Flow<'Input, 'Output>) (inputs: 'Input list) : 'Output list =
    let context = FlowContext()

    inputs
    |> List.map (fun input ->
        context.BeginStep()
        flow (box context) input)
