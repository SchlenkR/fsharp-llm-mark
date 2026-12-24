module Solution

open System.Collections.Generic

/// Per-run memory of all stateful lines in a flow.
type FlowMemory = Dictionary<int list, obj>

/// One instantiated flow. `Step` processes a single input; `Dispose` releases
/// resources held by this instantiation.
type FlowStep<'input, 'output> =
    abstract Step: 'input * FlowMemory * int list -> 'output
    abstract Dispose: unit -> unit

/// A reusable flow description. Each instantiation starts with fresh state.
type Flow<'input, 'output> = unit -> FlowStep<'input, 'output>

let private createStep
    (step: 'input * FlowMemory * int list -> 'output)
    (dispose: unit -> unit) : FlowStep<'input, 'output> =
    { new FlowStep<'input, 'output> with
        member _.Step(inputValue, memory, path) = step (inputValue, memory, path)
        member _.Dispose() = dispose () }

let private noDispose () = ()

let private readState<'state> (memory: FlowMemory) (path: int list) : 'state option =
    match memory.TryGetValue(path) with
    | true, (:? ('state option) as state) -> state
    | _ -> None

let private writeState<'state> (memory: FlowMemory) (path: int list) (state: 'state) =
    memory.[path] <- box (Some state)

/// The current input value.
let input : Flow<'input, 'input> =
    fun () ->
        createStep (fun (value, _, _) -> value) noDispose

/// The value received by this line in the previous step, or `start` in the first step.
/// The value received in the current step becomes the previous value for the next step.
let previous (start: 'value) (value: 'value) : Flow<'input, 'value> =
    fun () ->
        createStep
            (fun (_, memory, path) ->
                let before =
                    match readState<'value> memory path with
                    | Some previousValue -> previousValue
                    | None -> start
                writeState<'value> memory path value
                before)
            noDispose

/// Folds all values received by this line so far, including the current one,
/// and returns the new state.
let scan (folder: 'state -> 'value -> 'state) (start: 'state) (value: 'value) : Flow<'input, 'state> =
    fun () ->
        createStep
            (fun (_, memory, path) ->
                let oldState =
                    match readState<'state> memory path with
                    | Some state -> state
                    | None -> start
                let newState = folder oldState value
                writeState<'state> memory path newState
                newState)
            noDispose

type FlowBuilder() =

    member _.Return(value: 'output) : Flow<'input, 'output> =
        fun () -> createStep (fun (_, _, _) -> value) noDispose

    member _.ReturnFrom(flow: Flow<'input, 'output>) : Flow<'input, 'output> =
        flow

    member _.ReturnFromFinal(flow: Flow<'input, 'output>) : Flow<'input, 'output> =
        flow

    member _.Bind(source: Flow<'input, 'value>, next: 'value -> Flow<'input, 'output>) : Flow<'input, 'output> =
        fun () ->
            let sourceStep = source ()
            createStep
                (fun (inputValue, memory, path) ->
                    let value = sourceStep.Step(inputValue, memory, 0 :: path)
                    let restStep = (next value) ()
                    try
                        restStep.Step(inputValue, memory, 1 :: path)
                    finally
                        restStep.Dispose())
                (fun () -> sourceStep.Dispose())

    member this.BindReturn(source: Flow<'input, 'value>, convert: 'value -> 'output) : Flow<'input, 'output> =
        this.Bind(source, fun value -> this.Return(convert value))

    member _.MergeSources(left: Flow<'input, 'left>, right: Flow<'input, 'right>) : Flow<'input, 'left * 'right> =
        fun () ->
            let leftStep = left ()
            let rightStep =
                try right ()
                with _ ->
                    leftStep.Dispose()
                    reraise ()
            createStep
                (fun (inputValue, memory, path) ->
                    let leftValue = leftStep.Step(inputValue, memory, 0 :: path)
                    let rightValue = rightStep.Step(inputValue, memory, 1 :: path)
                    leftValue, rightValue)
                (fun () ->
                    try rightStep.Dispose()
                    finally leftStep.Dispose())

    member _.Zero() : Flow<'input, unit> =
        fun () -> createStep (fun (_, _, _) -> ()) noDispose

    member _.Delay(body: unit -> Flow<'input, 'output>) : Flow<'input, 'output> =
        fun () ->
            let flow = body ()
            flow ()

    member _.Run(flow: Flow<'input, 'output>) : Flow<'input, 'output> =
        flow

    member _.Combine(first: Flow<'input, unit>, rest: Flow<'input, 'output>) : Flow<'input, 'output> =
        fun () ->
            let firstStep = first ()
            let restStep =
                try rest ()
                with _ ->
                    firstStep.Dispose()
                    reraise ()
            createStep
                (fun (inputValue, memory, path) ->
                    firstStep.Step(inputValue, memory, 0 :: path) |> ignore
                    restStep.Step(inputValue, memory, 1 :: path))
                (fun () ->
                    try firstStep.Dispose()
                    finally restStep.Dispose())

    member _.While(condition: unit -> bool, body: Flow<'input, unit>) : Flow<'input, unit> =
        fun () ->
            let bodyStep = body ()
            createStep
                (fun (inputValue, memory, path) ->
                    while condition () do
                        bodyStep.Step(inputValue, memory, 0 :: path))
                (fun () -> bodyStep.Dispose())

    member _.For(items: seq<'item>, body: 'item -> Flow<'input, unit>) : Flow<'input, unit> =
        fun () ->
            createStep
                (fun (inputValue, memory, path) ->
                    let mutable index = 0
                    for item in items do
                        let itemStep = (body item) ()
                        try
                            itemStep.Step(inputValue, memory, 2 :: index :: path)
                        finally
                            itemStep.Dispose()
                        index <- index + 1)
                noDispose

    member _.TryWith(body: Flow<'input, 'output>, handler: exn -> Flow<'input, 'output>) : Flow<'input, 'output> =
        fun () ->
            try
                let bodyStep = body ()
                createStep
                    (fun (inputValue, memory, path) ->
                        try
                            bodyStep.Step(inputValue, memory, 0 :: path)
                        with error ->
                            let handlerStep = (handler error) ()
                            try
                                handlerStep.Step(inputValue, memory, 1 :: path)
                            finally
                                handlerStep.Dispose())
                    (fun () -> bodyStep.Dispose())
            with error ->
                let handlerStep = (handler error) ()
                createStep
                    (fun (inputValue, memory, path) -> handlerStep.Step(inputValue, memory, 1 :: path))
                    (fun () -> handlerStep.Dispose())

    member _.TryFinally(body: Flow<'input, 'output>, cleanup: unit -> unit) : Flow<'input, 'output> =
        fun () ->
            let bodyStep =
                try body ()
                with _ ->
                    cleanup ()
                    reraise ()
            createStep
                (fun (inputValue, memory, path) -> bodyStep.Step(inputValue, memory, 0 :: path))
                (fun () ->
                    try bodyStep.Dispose()
                    finally cleanup ())

    member _.Using(resource: 'resource, body: 'resource -> Flow<'input, 'output>) : Flow<'input, 'output> when 'resource :> System.IDisposable =
        fun () ->
            let bodyStep =
                try (body resource) ()
                with _ ->
                    if not (obj.ReferenceEquals(resource, null)) then
                        resource.Dispose()
                    reraise ()
            createStep
                (fun (inputValue, memory, path) -> bodyStep.Step(inputValue, memory, 0 :: path))
                (fun () ->
                    try bodyStep.Dispose()
                    finally
                        if not (obj.ReferenceEquals(resource, null)) then
                            resource.Dispose())

let flow = FlowBuilder()

/// Runs a flow over a list of inputs, starting with fresh memory.
let run (flow: Flow<'input, 'output>) (inputs: 'input list) : 'output list =
    let memory = FlowMemory()
    let stepper = flow ()
    try
        let mutable results = []
        for inputValue in inputs do
            results <- stepper.Step(inputValue, memory, []) :: results
        List.rev results
    finally
        stepper.Dispose()
