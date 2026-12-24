module Solution

open System.Collections.Generic

type Flow<'i, 'o> = private Flow of (int list -> Dictionary<int list, obj> -> 'i -> 'o)

let private runFlow (Flow f) path state input = f path state input

let input<'i> : Flow<'i, 'i> = Flow(fun _ _ x -> x)

let previous (start: 'a) (value: 'a) : Flow<'i, 'a> =
    Flow(fun path state _ ->
        match state.TryGetValue(path) with
        | true, v ->
            state[path] <- box value
            unbox<'a> v
        | _ ->
            state[path] <- box value
            start)

let scan (folder: 's -> 'a -> 's) (start: 's) (value: 'a) : Flow<'i, 's> =
    Flow(fun path state _ ->
        let current =
            match state.TryGetValue(path) with
            | true, v -> unbox<'s> v
            | _ -> start
        let next = folder current value
        state[path] <- box next
        next)

type FlowBuilder() =
    member _.Return(value: 'a) : Flow<'i, 'a> =
        Flow(fun _ _ _ -> value)

    member _.Bind(source: Flow<'i, 'a>, next: 'a -> Flow<'i, 'b>) : Flow<'i, 'b> =
        Flow(fun path state input ->
            let a = runFlow source (0 :: path) state input
            let (Flow g) = next a
            g (1 :: path) state input)

let flow = FlowBuilder()

let run (Flow f) (inputs: 'i list) : 'o list =
    let state = Dictionary<int list, obj>()
    inputs |> List.map (fun input -> f [] state input)
