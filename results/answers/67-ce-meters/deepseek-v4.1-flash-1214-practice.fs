module Solution

open System

type Context() =
    let mutable memory : obj[] = Array.zeroCreate 16
    let mutable initialized : bool[] = Array.zeroCreate 16
    let mutable cursor = 0

    member _.Reset() = cursor <- 0

    member _.NextSlot() =
        let i = cursor
        cursor <- cursor + 1
        if i >= memory.Length then
            let newSize = memory.Length * 2
            Array.Resize(&memory, newSize)
            Array.Resize(&initialized, newSize)
        i

    member _.Has(i: int) = initialized[i]

    member _.Get<'a>(i: int) : 'a = unbox memory[i]

    member _.Set(i: int, value: obj) =
        memory[i] <- value
        initialized[i] <- true

type Flow<'i, 'o> = Flow of (Context -> 'i -> 'o)

let inline runFlow (ctx: Context) (Flow f) (input: 'i) : 'o = f ctx input

let input : Flow<'i, 'i> = Flow (fun _ x -> x)

let previous (start: 'a) (value: 'a) : Flow<'i, 'a> =
    Flow (fun ctx _ ->
        let slot = ctx.NextSlot()
        let prev =
            if ctx.Has(slot) then ctx.Get<'a>(slot)
            else start
        ctx.Set(slot, box value)
        prev)

let scan (folder: 'state -> 'value -> 'state) (start: 'state) (value: 'value) : Flow<'i, 'state> =
    Flow (fun ctx _ ->
        let slot = ctx.NextSlot()
        let state =
            if ctx.Has(slot) then ctx.Get<'state>(slot)
            else start
        let newState = folder state value
        ctx.Set(slot, box newState)
        newState)

type FlowBuilder() =
    member _.Return(value: 'o) : Flow<'i, 'o> = Flow (fun _ _ -> value)
    member _.Bind(flow: Flow<'i, 'a>, next: 'a -> Flow<'i, 'b>) : Flow<'i, 'b> =
        Flow (fun ctx input ->
            let a = runFlow ctx flow input
            let nextFlow = next a
            runFlow ctx nextFlow input)
    member _.Delay(body: unit -> Flow<'i, 'o>) : Flow<'i, 'o> =
        Flow (fun ctx input -> runFlow ctx (body ()) input)
    member _.Run(flow: Flow<'i, 'o>) : Flow<'i, 'o> = flow

let flow = FlowBuilder()

let run (flow: Flow<'i, 'o>) (inputs: 'i list) : 'o list =
    let ctx = Context()
    [ for input in inputs do
        ctx.Reset()
        yield runFlow ctx flow input ]
