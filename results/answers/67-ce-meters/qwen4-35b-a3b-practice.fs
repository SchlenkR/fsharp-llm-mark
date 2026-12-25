module Solution

open System.Collections.Generic

// The context that is handed to a flow for one step.
// Input is the current step's input, boxed.
// Memory holds the per-line memories of the current run, keyed by a slot.
// NextSlot numbers the memory lines of the current step; it is reset for every step.
type Ctx =
    { Input : obj
      Memory : Dictionary<int, obj>
      mutable NextSlot : int }

// A flow consumes one input per step and produces one output per step.
type Flow<'i, 'a> = Flow of (Ctx -> 'a)

let private runFlow (Flow f) (ctx : Ctx) : 'a = f ctx

type FlowBuilder() =
    member _.Return(value : 'a) : Flow<'i, 'a> = Flow (fun _ -> value)

    member _.ReturnFrom(f : Flow<'i, 'a>) : Flow<'i, 'a> = f

    member _.Bind(f : Flow<'i, 'a>, k : 'a -> Flow<'i, 'b>) : Flow<'i, 'b> =
        Flow (fun ctx -> runFlow (k (runFlow f ctx)) ctx)

    member _.Zero() : Flow<'i, unit> = Flow (fun _ -> ())

    member _.Combine(first : Flow<'i, unit>, rest : Flow<'i, 'a>) : Flow<'i, 'a> =
        Flow (fun ctx ->
            runFlow first ctx |> ignore
            runFlow rest ctx)

    member _.Delay(body : unit -> Flow<'i, 'a>) : Flow<'i, 'a> = body ()

let flow = FlowBuilder()

// The input of the current step.
let input : Flow<'i, 'i> = Flow (fun ctx -> unbox<'i> ctx.Input)

// Returns the value this line received in the step before, or start in the first step.
// The current value is remembered for the next step.
let previous (start : 'a) (value : 'a) : Flow<'i, 'a> =
    Flow (fun ctx ->
        let slot = ctx.NextSlot
        ctx.NextSlot <- slot + 1

        let result =
            match ctx.Memory.TryGetValue slot with
            | true, stored -> unbox<'a> stored
            | false, _ -> start

        ctx.Memory.[slot] <- box value
        result)

// Folds over all values this line has received so far, the current one included,
// and returns the new state.
let scan (folder : 'state -> 'value -> 'state) (start : 'state) (value : 'value) : Flow<'i, 'state> =
    Flow (fun ctx ->
        let slot = ctx.NextSlot
        ctx.NextSlot <- slot + 1

        let values =
            match ctx.Memory.TryGetValue slot with
            | true, stored -> unbox<'value list> stored
            | false, _ -> []

        let all = values @ [ value ]
        ctx.Memory.[slot] <- box all
        List.fold folder start all)

// Runs a flow over a list of inputs, one step per input, and returns the list of outputs.
// Every call starts with empty memories and shares no state with any other call.
let run (theFlow : Flow<'i, 'a>) (inputs : 'i list) : 'a list =
    let memory = Dictionary<int, obj> ()

    inputs
    |> List.map (fun item ->
        let ctx = { Input = box item; Memory = memory; NextSlot = 0 }
        runFlow theFlow ctx)
