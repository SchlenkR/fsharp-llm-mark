module Solution

/// Memory belonging to one evaluation of one flow line.  Child memories are
/// created lazily, when a run first reaches the corresponding bind.
[<AllowNullLiteral>]
type FlowMemory() =
    let mutable value: obj option = None
    let mutable sourceMemory: FlowMemory = null
    let mutable nextMemory: FlowMemory = null

    member _.Value
        with get () = value
        and set newValue = value <- newValue

    member _.Source =
        if isNull sourceMemory then sourceMemory <- FlowMemory()
        sourceMemory

    member _.Next =
        if isNull nextMemory then nextMemory <- FlowMemory()
        nextMemory

/// A flow consumes one input and produces one output.  The memory argument is
/// supplied afresh by run, rather than captured by the flow itself.
type Flow<'input, 'output> = 'input -> FlowMemory -> 'output

let input: Flow<'a, 'a> = fun value _ -> value

let previous (start: 'a) (value: 'a) : Flow<'input, 'a> =
    fun _ memory ->
        let result =
            match memory.Value with
            | None -> start
            | Some oldValue -> unbox<'a> oldValue
        memory.Value <- Some(box value)
        result

let scan folder start value : Flow<'input, 'state> =
    fun _ memory ->
        let newState =
            match memory.Value with
            | None -> folder start value
            | Some oldState -> folder (unbox<'state> oldState) value
        memory.Value <- Some(box newState)
        newState

type FlowBuilder() =
    member _.Return(value: 'output) : Flow<'input, 'output> =
        fun _ _ -> value

    member _.Bind(source: Flow<'input, 'a>, next: 'a -> Flow<'input, 'output>) : Flow<'input, 'output> =
        fun value memory ->
            let output = source value memory.Source
            let continuation = next output
            continuation value memory.Next

let flow = FlowBuilder()

let run (work: Flow<'input, 'output>) inputs =
    let memory = FlowMemory()
    inputs |> List.map (fun value -> work value memory)
