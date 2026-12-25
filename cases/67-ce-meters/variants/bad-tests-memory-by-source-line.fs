module Solution

open System.Collections.Generic
open System.Diagnostics
open System.Threading

type Flow<'input, 'output> = 'input -> 'output

let private memory = new ThreadLocal<Dictionary<string, obj>>(fun () -> Dictionary())

let private callerLine () =
    StackTrace(1, true).GetFrames()
    |> Array.tryFind (fun frame ->
        let file = frame.GetFileName()
        not (isNull file) && not (file.EndsWith "Solution.fs"))
    |> Option.map (fun frame -> $"{frame.GetFileName()}:{frame.GetFileLineNumber()}")
    |> Option.defaultValue ""

let private exchange (start: 'state) (update: 'state -> 'state) line =
    let before =
        match memory.Value.TryGetValue line with
        | true, value -> unbox<'state> value
        | false, _ -> start

    let after = update before
    memory.Value[line] <- box after
    before, after

type FlowBuilder() =
    member _.Return(value: 'output) : Flow<'input, 'output> = fun _ -> value

    member _.Bind(source: Flow<'input, 'value>, next: 'value -> Flow<'input, 'output>) : Flow<'input, 'output> =
        fun input -> next (source input) input

let flow = FlowBuilder()

let input<'input> : Flow<'input, 'input> = id

let previous (start: 'value) (value: 'value) : Flow<'input, 'value> =
    let line = callerLine ()
    fun _ -> exchange start (fun _ -> value) line |> fst

let scan (folder: 'state -> 'value -> 'state) (start: 'state) (value: 'value) : Flow<'input, 'state> =
    let line = callerLine ()
    fun _ -> exchange start (fun state -> folder state value) line |> snd

let run (flow: Flow<'input, 'output>) (inputs: 'input list) =
    let outer = memory.Value
    memory.Value <- Dictionary()

    try
        inputs |> List.map flow
    finally
        memory.Value <- outer
