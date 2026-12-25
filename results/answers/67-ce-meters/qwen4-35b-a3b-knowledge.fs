module Solution

open System.Collections.Concurrent

type Cell<'T>(initial: 'T) =
    let mutable value = initial
    member _.Get() = value
    member _.Set(newValue: 'T) = value <- newValue

type StepEnv() =
    let previousSlots = ConcurrentDictionary<int, obj>()
    let scanSlots = ConcurrentDictionary<int, obj>()
    let mutable index = 0
    member _.BeginStep() = index <- 0
    member _.NextIndex() =
        let result = index
        index <- index + 1
        result
    member _.GetPrevious(key: int, factory: unit -> obj) = previousSlots.GetOrAdd(key, fun _ -> factory())
    member _.GetScan(key: int, factory: unit -> obj) = scanSlots.GetOrAdd(key, fun _ -> factory())

type Flow<'input, 'output> =
    { Run: 'input -> StepEnv -> 'output }

type FlowBuilder() =
    member _.Bind(flow: Flow<'input, 'value>, binder: 'value -> Flow<'input, 'rest>) : Flow<'input, 'rest> =
        { Run = fun input env ->
            let value = flow.Run input env
            let next = binder value
            next.Run input env }
    member _.Return(value: 'output) : Flow<'input, 'output> =
        { Run = fun _ _ -> value }
    member _.ReturnFrom(flow: Flow<'input, 'output>) = flow
    member _.Zero() : Flow<'input, unit> =
        { Run = fun _ _ -> () }
    member _.Delay(create: unit -> Flow<'input, 'output>) = create()
    member _.Combine(first: Flow<'input, unit>, second: Flow<'input, 'output>) : Flow<'input, 'output> =
        { Run = fun input env ->
            first.Run input env |> ignore
            second.Run input env }

let flow = FlowBuilder()

let input : Flow<'value, 'value> =
    { Run = fun value _ -> value }

let previous (start: 'value) (value: 'value) : Flow<'input, 'value> =
    { Run = fun _ env ->
        let key = env.NextIndex()
        let slot = unbox<Cell<'value option>> (env.GetPrevious(key, fun _ -> box (Cell<'value option>(None))))
        let result =
            match slot.Get() with
            | None -> start
            | Some previousValue -> previousValue
        slot.Set(Some value)
        result }

let scan (folder: 'state -> 'value -> 'state) (start: 'state) (value: 'value) : Flow<'input, 'state> =
    { Run = fun _ env ->
        let key = env.NextIndex()
        let slot = unbox<Cell<'state option>> (env.GetScan(key, fun _ -> box (Cell<'state option>(None))))
        let current =
            match slot.Get() with
            | None -> start
            | Some state -> state
        let next = folder current value
        slot.Set(Some next)
        next }

let run (flow: Flow<'input, 'output>) (inputs: 'input list) : 'output list =
    let env = StepEnv()
    let step state input = (env.BeginStep(); flow.Run input env :: state)
    inputs |> List.fold step [] |> List.rev
