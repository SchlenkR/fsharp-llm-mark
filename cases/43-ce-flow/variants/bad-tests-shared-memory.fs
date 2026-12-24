module Solution

open System.Collections.Generic

type Memory = {
    Cells: List<obj>
    mutable Next: int
}

type Flow<'input, 'output> = Flow of ('input -> Memory -> 'output)

let private cell (start: 'state) change =
    fun (memory: Memory) ->
        let index = memory.Next
        memory.Next <- index + 1
        if memory.Cells.Count = index then memory.Cells.Add(box start)
        let output, state = change (unbox<'state> memory.Cells[index])
        memory.Cells[index] <- box state
        output

type FlowBuilder() =
    member _.Return value = Flow (fun _ _ -> value)

    member _.Bind(Flow source, next) =
        Flow (fun input memory ->
            let (Flow rest) = next (source input memory)
            rest input memory)

let flow = FlowBuilder()
let input<'value> : Flow<'value, 'value> = Flow (fun value _ -> value)
let previous start value = Flow (fun _ -> cell start (fun state -> state, value))
let scan folder start value = Flow (fun _ -> cell start (fun state -> let next = folder state value in next, next))

let private shared = { Cells = List<obj>(); Next = 0 }

let run (Flow step) inputs =
    inputs
    |> List.map (fun value ->
        shared.Next <- 0
        step value shared)
