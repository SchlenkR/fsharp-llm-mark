module Solution

type Flow<'input, 'memory, 'output> = private Flow of ('input -> 'memory option -> 'output * 'memory)

type FlowBuilder() =
    member _.Return value = Flow (fun _ _ -> value, ())

    member _.Bind(Flow source, next) =
        Flow (fun input memory ->
            let value, first = source input (Option.map fst memory)
            let (Flow rest) = next value
            let output, second = rest input (Option.map snd memory)
            output, (first, second))

let flow = FlowBuilder()

let input<'input> : Flow<'input, unit, 'input> = Flow (fun input _ -> input, ())

let private remember start update =
    Flow (fun _ memory -> memory |> Option.defaultValue start |> update)

let previous start value = remember start (fun last -> if last = value then last, last else last, value)

let scan folder start value =
    remember start (fun state ->
        let next = folder state value
        next, next)

let run (Flow step) inputs =
    inputs
    |> List.mapFold (fun memory input ->
        let output, next = step input memory
        output, Some next) None
    |> fst
