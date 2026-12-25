module Solution

[<Sealed>]
type Flow<'Input, 'Output> internal (init: unit -> obj, step: obj -> 'Input -> 'Output * obj) =
    member internal _.Init() = init()
    member internal _.Step(state: obj, input: 'Input) = step state input

let private createFlow<'Input, 'Output>
    (init: unit -> obj)
    (step: obj -> 'Input -> 'Output * obj)
    : Flow<'Input, 'Output> =
    Flow<'Input, 'Output>(init, step)

type private BindState =
    { FirstState: obj
      SecondState: obj
      HasSecondState: bool }

let input<'Input> : Flow<'Input, 'Input> =
    createFlow
        (fun () -> null)
        (fun _ current -> current, null)

let private pure<'Input, 'Output> (value: 'Output) : Flow<'Input, 'Output> =
    createFlow
        (fun () -> null)
        (fun _ _ -> value, null)

let private bind<'Input, 'Value, 'Output>
    (first: Flow<'Input, 'Value>)
    (continuation: 'Value -> Flow<'Input, 'Output>)
    : Flow<'Input, 'Output> =
    createFlow
        (fun () ->
            box
                { FirstState = first.Init()
                  SecondState = null
                  HasSecondState = false })
        (fun state input ->
            let bindState = unbox<BindState> state
            let value, firstState' = first.Step(bindState.FirstState, input)
            let second = continuation value

            let secondState =
                if bindState.HasSecondState then
                    bindState.SecondState
                else
                    second.Init()

            let output, secondState' = second.Step(secondState, input)

            output,
            box
                { FirstState = firstState'
                  SecondState = secondState'
                  HasSecondState = true })

let previous<'Value, 'Input> (start: 'Value) (value: 'Value) : Flow<'Input, 'Value> =
    createFlow
        (fun () -> box (None : 'Value option))
        (fun state _ ->
            let previousValue = unbox<'Value option> state

            let output =
                match previousValue with
                | None -> start
                | Some previousValue -> previousValue

            let nextState = box (Some value)
            output, nextState)

let scan<'State, 'Value, 'Input>
    (folder: 'State -> 'Value -> 'State)
    (start: 'State)
    (value: 'Value)
    : Flow<'Input, 'State> =
    createFlow
        (fun () -> box start)
        (fun state _ ->
            let currentState = unbox<'State> state
            let nextState = folder currentState value
            nextState, box nextState)

type FlowBuilder() =
    member _.Return(value: 'Output) : Flow<'Input, 'Output> = pure value
    member _.ReturnFrom(f: Flow<'Input, 'Output>) : Flow<'Input, 'Output> = f

    member _.Bind
        (
            first: Flow<'Input, 'Value>,
            continuation: 'Value -> Flow<'Input, 'Output>
        ) : Flow<'Input, 'Output> =
        bind first continuation

let flow = FlowBuilder()

let run<'Input, 'Output> (f: Flow<'Input, 'Output>) (inputs: 'Input list) : 'Output list =
    let rec loop state remaining acc =
        match remaining with
        | [] -> List.rev acc
        | inputValue :: rest ->
            let output, nextState = f.Step(state, inputValue)
            loop nextState rest (output :: acc)

    loop (f.Init()) inputs []
