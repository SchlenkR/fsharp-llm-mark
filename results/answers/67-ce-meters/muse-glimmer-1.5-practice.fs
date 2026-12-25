module Solution

type FlowContext() =
    let mutable values: obj array = [||]
    let mutable initialized: bool array = [||]
    let mutable nextIndex = 0

    member _.Reset() =
        nextIndex <- 0

    member private _.Ensure(idx: int) =
        if idx >= values.Length then
            let newSize =
                if values.Length = 0 then
                    max 4 (idx + 1)
                else
                    max (idx + 1) (values.Length * 2)

            let newValues = Array.zeroCreate<obj> newSize
            let newInitialized = Array.zeroCreate<bool> newSize
            Array.blit values 0 newValues 0 values.Length
            Array.blit initialized 0 newInitialized 0 initialized.Length
            values <- newValues
            initialized <- newInitialized

    member self.AllocateSlot() : int =
        let idx = nextIndex
        nextIndex <- idx + 1
        self.Ensure(idx)
        idx

    member _.IsInitialized(idx: int) : bool =
        initialized[idx]

    member _.GetValue<'T>(idx: int) : 'T =
        unbox<'T> values[idx]

    member _.SetValue(idx: int, value: obj) : unit =
        values[idx] <- value
        initialized[idx] <- true

type Flow<'In, 'Out> =
    | Flow of (FlowContext -> 'In -> 'Out)

let private stepFlow (Flow step) (ctx: FlowContext) (input: 'In) : 'Out =
    step ctx input

type FlowBuilder() =
    member _.Return(value: 'a) : Flow<'b, 'a> =
        Flow(fun _ctx _input -> value)

    member _.ReturnFrom(flow: Flow<'In, 'Out>) : Flow<'In, 'Out> =
        flow

    member _.Bind(source: Flow<'In, 'a>, continuation: 'a -> Flow<'In, 'Out>) : Flow<'In, 'Out> =
        Flow(fun ctx input ->
            let value = stepFlow source ctx input
            stepFlow (continuation value) ctx input)

    member _.BindReturn(source: Flow<'In, 'a>, convert: 'a -> 'Out) : Flow<'In, 'Out> =
        Flow(fun ctx input -> convert (stepFlow source ctx input))

    member _.Delay(body: unit -> Flow<'In, 'Out>) : Flow<'In, 'Out> =
        Flow(fun ctx input -> stepFlow (body ()) ctx input)

    member _.Run(body: Flow<'In, 'Out>) : Flow<'In, 'Out> =
        body

    member _.Zero() : Flow<'In, unit> =
        Flow(fun _ctx _input -> ())

    member _.Combine(first: Flow<'In, unit>, rest: Flow<'In, 'Out>) : Flow<'In, 'Out> =
        Flow(fun ctx input ->
            stepFlow first ctx input |> ignore
            stepFlow rest ctx input)

    member _.MergeSources(left: Flow<'In, 'a>, right: Flow<'In, 'b>) : Flow<'In, 'a * 'b> =
        Flow(fun ctx input ->
            let a = stepFlow left ctx input
            let b = stepFlow right ctx input
            a, b)

let flow = FlowBuilder()

let input =
    Flow(fun _ctx value -> value)

let previous (start: 'a) (value: 'a) : Flow<'b, 'a> =
    Flow(fun ctx _input ->
        let idx = ctx.AllocateSlot()
        if ctx.IsInitialized(idx) then
            let prev = ctx.GetValue<'a>(idx)
            ctx.SetValue(idx, box value)
            prev
        else
            ctx.SetValue(idx, box value)
            start)

let scan (folder: 'state -> 'value -> 'state) (start: 'state) (value: 'value) : Flow<'b, 'state> =
    Flow(fun ctx _input ->
        let idx = ctx.AllocateSlot()
        if ctx.IsInitialized(idx) then
            let oldState = ctx.GetValue<'state>(idx)
            let newState = folder oldState value
            ctx.SetValue(idx, box newState)
            newState
        else
            let newState = folder start value
            ctx.SetValue(idx, box newState)
            newState)

let run (f: Flow<'In, 'Out>) (inputs: 'In list) : 'Out list =
    let ctx = FlowContext()
    let mutable remaining = inputs
    let mutable accRev: 'Out list = []
    let mutable finished = false

    while not finished do
        match remaining with
        | [] -> finished <- true
        | x :: rest ->
            ctx.Reset()
            accRev <- stepFlow f ctx x :: accRev
            remaining <- rest

    List.rev accRev
