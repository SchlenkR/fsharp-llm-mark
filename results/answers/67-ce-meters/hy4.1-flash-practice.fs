module Solution

open System.Collections.Generic

type private Frame() =
    let cells = Dictionary<int, obj>()
    let cached = Dictionary<int, obj>()
    let children = Dictionary<int, Frame>()

    member _.Cell<'T>(index: int, initial: 'T) : 'T ref =
        let mutable found = Unchecked.defaultof<obj>
        if cells.TryGetValue(index, &found) then
            found :?> 'T ref
        else
            let cell = ref initial
            cells.Add(index, box cell)
            cell

    member _.CachedByKey<'T>(key: obj, create: unit -> 'T) : 'T =
        let mutable found = Unchecked.defaultof<obj>
        if cached.TryGetValue(0, &found) then
            let cachedKey, cachedValue = (found :?> (obj * obj))
            if obj.ReferenceEquals(cachedKey, key) then
                cachedValue :?> 'T
            else
                let value = create () |> box
                cached.[0] <- box (key, value)
                value :?> 'T
        else
            let value = create () |> box
            cached.Add(0, box (key, value))
            value :?> 'T

    member _.Child(index: int) : Frame =
        let mutable found = Unchecked.defaultof<Frame>
        if children.TryGetValue(index, &found) then
            found
        else
            let child = Frame()
            children.Add(index, child)
            child

type Flow<'input, 'output> = private Flow of (Frame -> 'input -> 'output)

let private step (Flow run) frame input = run frame input

type FlowBuilder() =
    member _.Return(value: 'output) : Flow<'input, 'output> =
        Flow(fun _ _ -> value)

    member _.ReturnFrom(flow: Flow<'input, 'output>) : Flow<'input, 'output> =
        flow

    member _.Zero() : Flow<'input, unit> =
        Flow(fun _ _ -> ())

    member _.Bind(source: Flow<'input, 'value>, next: 'value -> Flow<'input, 'output>) : Flow<'input, 'output> =
        Flow(fun frame input ->
            let value = step source (frame.Child 0) input
            let rest = next value
            step rest (frame.Child 1) input)

    member _.Combine(first: Flow<'input, unit>, rest: Flow<'input, 'output>) : Flow<'input, 'output> =
        Flow(fun frame input ->
            step first (frame.Child 0) input |> ignore
            step rest (frame.Child 1) input)

    member _.Delay(body: unit -> Flow<'input, 'output>) : Flow<'input, 'output> =
        Flow(fun frame input ->
            let bodyFlow = frame.CachedByKey(box body, body)
            step bodyFlow frame input)

    member _.Run(flow: Flow<'input, 'output>) : Flow<'input, 'output> =
        flow

let flow = FlowBuilder()

let input<'input> : Flow<'input, 'input> =
    Flow(fun _ value -> value)

let previous<'input, 'value> (start: 'value) (value: 'value) : Flow<'input, 'value> =
    Flow(fun frame _ ->
        let memory = frame.Cell(0, start)
        let result = memory.Value
        memory.Value <- value
        result)

let scan<'input, 'state, 'value> (folder: 'state -> 'value -> 'state) (start: 'state) (value: 'value) : Flow<'input, 'state> =
    Flow(fun frame _ ->
        let memory = frame.Cell(0, start)
        let state = folder memory.Value value
        memory.Value <- state
        state)

let run (flow: Flow<'input, 'output>) (inputs: 'input list) : 'output list =
    let frame = Frame()
    [ for value in inputs -> step flow frame value ]
