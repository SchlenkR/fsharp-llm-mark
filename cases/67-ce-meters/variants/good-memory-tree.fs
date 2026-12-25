module Solution

type Memory() =
    let first = lazy Memory()
    let second = lazy Memory()
    member val Value: obj option = None with get, set
    member _.First = first.Value
    member _.Second = second.Value

type Flow<'input, 'output> = 'input -> Memory -> 'output

type FlowBuilder() =
    member _.Return(value: 'output) : Flow<'input, 'output> = fun _ _ -> value

    member _.Bind(source: Flow<'input, 'value>, next: 'value -> Flow<'input, 'output>) : Flow<'input, 'output> =
        fun input memory ->
            let value = source input memory.First
            next value input memory.Second

let flow = FlowBuilder()

let input<'input> : Flow<'input, 'input> = fun input _ -> input

let private exchange (start: 'state) (update: 'state -> 'state) (memory: Memory) =
    let before = memory.Value |> Option.map unbox<'state> |> Option.defaultValue start
    let after = update before
    memory.Value <- Some(box after)
    before, after

let previous (start: 'value) (value: 'value) : Flow<'input, 'value> =
    fun _ memory -> exchange start (fun _ -> value) memory |> fst

let scan (folder: 'state -> 'value -> 'state) (start: 'state) (value: 'value) : Flow<'input, 'state> =
    fun _ memory -> exchange start (fun state -> folder state value) memory |> snd

let run (flow: Flow<'input, 'output>) (inputs: 'input list) =
    let memory = Memory()
    inputs |> List.map (fun input -> flow input memory)
