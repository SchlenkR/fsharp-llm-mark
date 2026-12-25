module Solution

/// The memory that the flows of one run carry from one step to the next.
/// A run starts with Empty. Every step threads the memory through the block,
/// and the memory that comes out of one step goes into the next one.
type Memory =
    | Empty
    | Pair of Memory * Memory
    | Held of obj

/// A flow takes one input per step, returns one output per step and can
/// remember something from one step to the next.
type Flow<'inp, 'out> = Memory -> 'inp -> 'out * Memory

/// The input of the current step.
let input : Flow<'inp, 'inp> =
    fun memory step -> (step, memory)

/// Returns the value this line received in the step before, and start in the
/// first step.
let previous (start: 'value) (value: 'value) : Flow<'inp, 'value> =
    fun memory _ ->
        match memory with
        | Held last -> (unbox last, Held (box value))
        | _ -> (start, Held (box value))

/// Folds over all values this line has received so far, the current one
/// included, and returns the new state.
let scan (folder: 'state -> 'value -> 'state) (start: 'state) (value: 'value) : Flow<'inp, 'state> =
    fun memory _ ->
        let state =
            match memory with
            | Held held -> unbox held
            | _ -> start
        let nextState = folder state value
        (nextState, Held (box nextState))

/// The builder behind flow { ... } blocks.
///
/// The memory of a block mirrors the structure of the block: every let! line
/// owns the first component of a Pair, the rest of the block owns the second
/// one. The memory is an immutable value threaded through the steps of a run,
/// so every call of run has memories of its own, and calls can overlap on
/// different threads or inside a step of another call.
type FlowBuilder() =

    member _.Return<'inp, 'out>(value: 'out) : Flow<'inp, 'out> =
        fun memory _ -> (value, memory)

    member _.ReturnFrom<'inp, 'out>(flow: Flow<'inp, 'out>) : Flow<'inp, 'out> =
        flow

    member _.Yield<'inp, 'out>(value: 'out) : Flow<'inp, 'out> =
        fun memory _ -> (value, memory)

    member _.YieldFrom<'inp, 'out>(flow: Flow<'inp, 'out>) : Flow<'inp, 'out> =
        flow

    member _.Zero<'inp>() : Flow<'inp, unit> =
        fun memory _ -> ((), memory)

    // Nothing runs while a block is built. The body is kept and called once
    // per step, in Run.
    member _.Delay<'inp, 'a>(body: unit -> Flow<'inp, 'a>) : unit -> Flow<'inp, 'a> =
        body

    member _.Run<'inp, 'a>(body: unit -> Flow<'inp, 'a>) : Flow<'inp, 'a> =
        fun memory step -> body () memory step

    // One let! line. The line's own memory is the first component of the pair,
    // the memory of the rest of the block is the second one.
    member _.Bind<'inp, 'a, 'b>(source: Flow<'inp, 'a>, next: 'a -> Flow<'inp, 'b>) : Flow<'inp, 'b> =
        fun memory step ->
            let sourceMemory, restMemory =
                match memory with
                | Pair (sourcePart, restPart) -> (sourcePart, restPart)
                | _ -> (Empty, Empty)
            let value, sourceMemory' = source sourceMemory step
            let result, restMemory' = next value restMemory step
            (result, Pair (sourceMemory', restMemory'))

    member _.Combine<'inp, 'a>(first: Flow<'inp, unit>, second: unit -> Flow<'inp, 'a>) : Flow<'inp, 'a> =
        fun memory step ->
            let firstMemory, secondMemory =
                match memory with
                | Pair (firstPart, secondPart) -> (firstPart, secondPart)
                | _ -> (Empty, Empty)
            let (), firstMemory' = first firstMemory step
            let result, secondMemory' = (second ()) secondMemory step
            (result, Pair (firstMemory', secondMemory'))

    member _.While<'inp>(condition: unit -> bool, body: unit -> Flow<'inp, unit>) : Flow<'inp, unit> =
        fun memory step ->
            let mutable current = memory
            while condition () do
                let (), nextMemory = (body ()) current step
                current <- nextMemory
            ((), current)

    member _.For<'inp, 'item>(items: seq<'item>, body: 'item -> Flow<'inp, unit>) : Flow<'inp, unit> =
        fun memory step ->
            let mutable current = memory
            for item in items do
                let (), nextMemory = body item current step
                current <- nextMemory
            ((), current)

    member _.TryWith<'inp, 'a>(body: unit -> Flow<'inp, 'a>, handler: exn -> Flow<'inp, 'a>) : Flow<'inp, 'a> =
        fun memory step ->
            try (body ()) memory step
            with error -> (handler error) memory step

    member _.TryFinally<'inp, 'a>(body: unit -> Flow<'inp, 'a>, compensation: unit -> unit) : Flow<'inp, 'a> =
        fun memory step ->
            try (body ()) memory step
            finally compensation ()

    member _.Using<'inp, 'resource, 'a when 'resource :> System.IDisposable>(resource: 'resource, body: 'resource -> Flow<'inp, 'a>) : Flow<'inp, 'a> =
        fun memory step ->
            use disposable = resource
            body disposable memory step

/// The builder used by flow { ... }.
let flow = FlowBuilder()

/// Runs a flow over a list of inputs, one step per input, and returns the list
/// of outputs. Every call starts with empty memories, so calls can overlap on
/// different threads or inside a step of another call.
let run (flow: Flow<'inp, 'out>) (inputs: 'inp list) : 'out list =
    let outputs, _ = List.mapFold (fun memory step -> flow memory step) Empty inputs
    outputs
