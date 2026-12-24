module Solution

open System.Collections.Generic

type EvalContext internal (path: int list, memories: Dictionary<int list * int, obj>) =
    internal member _.Path = path
    internal member _.Memories = memories
    internal member _.Child index =
        EvalContext(index :: path, memories)

type Flow<'input, 'output> = EvalContext -> 'input -> 'output

type FlowBuilder() =
    member _.Bind
        (source: Flow<'input, 'value>,
         rest: 'value -> Flow<'input, 'output>) : Flow<'input, 'output> =
        fun context input ->
            let value = source (context.Child 0) input
            let restFlow = rest value
            restFlow (context.Child 1) input

    member _.Return (value: 'output) : Flow<'input, 'output> =
        fun _ _ -> value

    member _.Delay (f: unit -> Flow<'input, 'output>) : Flow<'input, 'output> =
        f()

    member _.Run (source: Flow<'input, 'output>) : Flow<'input, 'output> =
        source

let flow = FlowBuilder()

let input : Flow<'input, 'input> =
    fun _ value -> value

let previous (start: 'value) (value: 'value) : Flow<'input, 'value> =
    fun context _ ->
        let key = (context.Path, 0)
        let oldValue =
            match context.Memories.TryGetValue key with
            | true, stored -> unbox<'value> stored
            | _ -> start
        context.Memories[key] <- box value
        oldValue

let scan (folder: 'state -> 'value -> 'state) (start: 'state) (value: 'value) : Flow<'input, 'state> =
    fun context _ ->
        let key = (context.Path, 1)
        let currentState =
            match context.Memories.TryGetValue key with
            | true, stored -> unbox<'state> stored
            | _ -> start
        let nextState = folder currentState value
        context.Memories[key] <- box nextState
        nextState

let run (flow: Flow<'input, 'output>) (inputs: 'input list) : 'output list =
    let context = EvalContext([], Dictionary<int list * int, obj>())
    List.map (flow context) inputs
