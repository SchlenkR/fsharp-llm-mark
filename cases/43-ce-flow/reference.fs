module Solution

type Flow<'input, 'state, 'output> = Flow of ('input -> 'state option -> 'output * 'state)

type FlowBuilder() =
    member _.Return value = Flow (fun _ (_: unit option) -> value, ())

    member _.Bind(Flow source, next) =
        Flow (fun input state ->
            let value, first = source input (Option.map fst state)
            let (Flow rest) = next value
            let output, second = rest input (Option.map snd state)
            output, (first, second))

let flow = FlowBuilder()

let input<'value> : Flow<'value, unit, 'value> = Flow (fun value _ -> value, ())

let previous start value = Flow (fun _ state -> Option.defaultValue start state, value)

let scan folder start value =
    Flow (fun _ state ->
        let next = folder (Option.defaultValue start state) value
        next, next)

let run (Flow step) inputs =
    inputs
    |> List.mapFold (fun state value ->
        let output, next = step value state
        output, Some next) None
    |> fst
