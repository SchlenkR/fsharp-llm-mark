module Solution

open System.Collections.Generic

/// The state belonging to one call of run. It is deliberately not stored in
/// a flow: flows are descriptions and can therefore be shared by runs.
type RunMemory = {
    Cells: Dictionary<int list, obj>
}

/// The position of the flow currently being evaluated in the tree of let!
/// lines. NextChild is local to one step.
type StepContext = {
    Memory: RunMemory
    Path: int list
    mutable NextChild: int
}

/// A flow consumes one input and produces one output for a step.
type Flow<'input, 'output> =
    | Flow of (StepContext -> 'input -> 'output)

module internal FlowImpl =
    let evaluate (Flow step) context input =
        step context input

    let child (context: StepContext) =
        let index = context.NextChild
        context.NextChild <- index + 1
        { Memory = context.Memory
          Path = index :: context.Path
          NextChild = 0 }

    let get<'T> (context: StepContext) (start: 'T) : 'T =
        match context.Memory.Cells.TryGetValue(context.Path) with
        | true, value -> unbox<'T> value
        | false, _ -> start

    let set<'T> (context: StepContext) (value: 'T) =
        context.Memory.Cells.[context.Path] <- box value

/// The computation-expression builder for flows.
type FlowBuilder() =
    member _.Return(value: 'output) : Flow<'input, 'output> =
        Flow(fun _ _ -> value)

    member _.Bind(source: Flow<'input, 'a>, next: 'a -> Flow<'input, 'b>) : Flow<'input, 'b> =
        Flow(fun context input ->
            let sourceContext = FlowImpl.child context
            let value = FlowImpl.evaluate source sourceContext input
            FlowImpl.evaluate (next value) context input)

    member _.Delay(body: unit -> Flow<'input, 'output>) : Flow<'input, 'output> =
        Flow(fun context input ->
            FlowImpl.evaluate (body ()) context input)

let flow = FlowBuilder()

/// The input of the current step.
let input: Flow<'input, 'input> =
    Flow(fun _ value -> value)

/// Remember the value supplied to this line and return its predecessor.
let previous (start: 'value) (value: 'value) : Flow<'input, 'value> =
    Flow(fun context _ ->
        let before = FlowImpl.get context start
        FlowImpl.set context value
        before)

/// Fold the values supplied to this line, including the current value.
let scan (folder: 'state -> 'value -> 'state) (start: 'state) (value: 'value) : Flow<'input, 'state> =
    Flow(fun context _ ->
        let state = FlowImpl.get context start
        let newState = folder state value
        FlowImpl.set context newState
        newState)

/// Run a flow with fresh memories for every call.
let run (flow: Flow<'input, 'output>) (inputs: 'input list) : 'output list =
    let memory = { Cells = Dictionary<int list, obj>() }
    let outputs = ResizeArray<'output>()

    for value in inputs do
        let context = { Memory = memory; Path = []; NextChild = 0 }
        outputs.Add(FlowImpl.evaluate flow context value)

    List.ofSeq outputs
