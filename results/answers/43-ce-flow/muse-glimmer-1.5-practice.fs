module Solution

open System
open System.Collections.Generic
open System.Diagnostics
open System.Threading

type Flow<'In, 'Out> = 'In -> 'Out

type private Scope() =
    let cells = Dictionary<int, obj>()
    member _.GetOrAdd(id: int, init: obj) =
        match cells.TryGetValue(id) with
        | true, v -> v
        | false, _ -> cells.[id] <- init; init
    member _.Set(id: int, v: obj) = cells.[id] <- v

type private RunContext() =
    member val Scopes = Dictionary<int, Scope>()
    member val CurrentScope: Scope option = None with get, set

let private ctx = ThreadLocal<RunContext option>()

let private nextId = ref 0
let private freshId() =
    Interlocked.Increment(nextId)

let private callSiteId() =
    try
        let st = StackTrace(1, true)
        // find first frame outside this module
        let frames = st.GetFrames()
        let mutable id = 0
        let mutable found = false
        for f in frames do
            if not found then
                let m = f.GetMethod()
                if m <> null && not (m.DeclaringType <> null && m.DeclaringType.Name.StartsWith("Solution")) then
                    id <- (f.GetFileName() |> hash) ^^^ (f.GetFileLineNumber() * 1000003)
                    found <- true
        if id = 0 then
            // fallback: use first frame line
            let f0 = frames.[0]
            id <- f0.GetFileLineNumber() * 1000003 + f0.GetILOffset()
        id
    with _ -> 0

let private currentScope() =
    match ctx.Value with
    | None -> failwith "flow used outside run"
    | Some c ->
        match c.CurrentScope with
        | Some s -> s
        | None -> failwith "no scope"

type FlowBuilder() =
    member _.Return(value: 'a) : Flow<'In, 'a> = fun _ -> value
    member _.ReturnFrom(flow: Flow<'In, 'a>) : Flow<'In, 'a> = flow
    member _.Bind(source: Flow<'In, 'a>, next: 'a -> Flow<'In, 'b>) : Flow<'In, 'b> =
        let bindId = callSiteId()
        fun input ->
            let c =
                match ctx.Value with
                | Some c -> c
                | None -> failwith "flow used outside run"
            let scope =
                match c.Scopes.TryGetValue(bindId) with
                | true, s -> s
                | false, _ ->
                    let s = Scope()
                    c.Scopes.[bindId] <- s
                    s
            let prevScope = c.CurrentScope
            c.CurrentScope <- Some scope
            let v = source input
            c.CurrentScope <- prevScope
            let rest = next v
            rest input

let flow = FlowBuilder()

let input : Flow<'a, 'a> = fun x -> x

let previous start value : Flow<'In, 'a> =
    let id = callSiteId()
    fun _ ->
        let scope = currentScope()
        let prev = scope.GetOrAdd(id, box start)
        scope.Set(id, box value)
        unbox<'a> prev

let scan folder start value : Flow<'In, 'a> =
    let id = callSiteId()
    fun _ ->
        let scope = currentScope()
        let oldState = unbox<'a> (scope.GetOrAdd(id, box start))
        let newState = folder oldState value
        scope.Set(id, box newState)
        newState

let run (flow: Flow<'In, 'Out>) (inputs: 'In list) : 'Out list =
    let c = RunContext()
    let old = ctx.Value
    ctx.Value <- Some c
    try
        inputs |> List.map (fun inp -> flow inp)
    finally
        ctx.Value <- old
