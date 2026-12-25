module Solution

open System.Collections.Generic

type Memory = {
    Cells: List<obj>
    mutable Next: int
}

type Flow<'input, 'output> = Flow of ('input -> 'output)

let private current = new System.Threading.ThreadLocal<Memory>(fun () -> { Cells = List<obj>(); Next = 0 })

let private cell (start: 'state) (update: 'state -> 'output * 'state) =
    Flow (fun _ ->
        let memory = current.Value
        let index = memory.Next
        memory.Next <- index + 1
        if memory.Cells.Count = index then memory.Cells.Add(box start)
        let output, state = update (unbox<'state> memory.Cells[index])
        memory.Cells[index] <- box state
        output)

type FlowBuilder() =
    member _.Return value = Flow (fun _ -> value)

    member _.Bind(Flow source, next) =
        Flow (fun input ->
            let (Flow rest) = next (source input)
            rest input)

let flow = FlowBuilder()
let input<'input> : Flow<'input, 'input> = Flow (fun input -> input)
let previous start value = cell start (fun last -> last, value)

let scan folder start value =
    cell start (fun state ->
        let next = folder state value
        next, next)

let run (Flow step) inputs =
    let cells = List.ofSeq current.Value.Cells
    current.Value.Cells.Clear()

    try
        inputs
        |> List.map (fun input ->
            current.Value.Next <- 0
            step input)
    finally
        current.Value.Cells.Clear()
        current.Value.Cells.AddRange cells
