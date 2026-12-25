module Solution

open System.Collections.Generic

type Memory = {
    Cells: List<obj>
    mutable Next: int
}

type Flow<'input, 'output> = Flow of ('input -> Memory -> 'output)

let private cell (start: 'state) (update: 'state -> 'output * 'state) =
    Flow (fun _ memory ->
        let index = memory.Next
        memory.Next <- index + 1
        if memory.Cells.Count = index then memory.Cells.Add(box start)
        let output, state = update (unbox<'state> memory.Cells[index])
        memory.Cells[index] <- box state
        output)

type FlowBuilder() =
    member _.Return value = Flow (fun _ _ -> value)

    member _.Bind(Flow source, next) =
        Flow (fun input memory ->
            let (Flow rest) = next (source input memory)
            rest input memory)

let flow = FlowBuilder()
let input<'input> : Flow<'input, 'input> = Flow (fun input _ -> input)
let previous start value = cell start (fun last -> last, value)

let scan folder start value =
    cell start (fun state ->
        let next = folder state value
        next, next)

let private memory = { Cells = List<obj>(); Next = 0 }

let run (Flow step) inputs =
    inputs
    |> List.map (fun input ->
        memory.Next <- 0
        step input memory)
