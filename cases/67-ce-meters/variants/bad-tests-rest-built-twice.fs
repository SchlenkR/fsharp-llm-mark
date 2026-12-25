module Solution

type Cell<'state> = { mutable State: 'state }

type Block = {
    First: obj
    mutable Rest: obj option
}

type Flow<'input, 'output> = {
    NewMemory: unit -> obj
    Step: 'input -> obj -> 'output
}

let private stateless compute = {
    NewMemory = fun () -> obj ()
    Step = fun input _ -> compute input
}

type FlowBuilder() =
    member _.Return(value: 'output) : Flow<'input, 'output> = stateless (fun _ -> value)

    member _.Bind(source: Flow<'input, 'value>, next: 'value -> Flow<'input, 'output>) : Flow<'input, 'output> = {
        NewMemory = fun () -> box { First = source.NewMemory(); Rest = None }
        Step =
            fun input memory ->
                let block = unbox<Block> memory
                let value = source.Step input block.First
                if block.Rest.IsNone then block.Rest <- Some((next value).NewMemory())
                (next value).Step input block.Rest.Value
    }

let flow = FlowBuilder()
let input<'input> : Flow<'input, 'input> = stateless id

let private remember (start: 'state) (update: 'state -> 'output * 'state) : Flow<'input, 'output> = {
    NewMemory = fun () -> box { State = start }
    Step =
        fun _ memory ->
            let cell = unbox<Cell<'state>> memory
            let output, state = update cell.State
            cell.State <- state
            output
}

let previous start value = remember start (fun last -> last, value)

let scan folder start value =
    remember start (fun state ->
        let next = folder state value
        next, next)

let run (flow: Flow<'input, 'output>) (inputs: 'input list) =
    let memory = flow.NewMemory()
    inputs |> List.map (fun input -> flow.Step input memory)
