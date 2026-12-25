module Solution

type internal Memory =
    | Empty
    | Pair of Memory * Memory
    | Boxed of obj

type Flow<'input, 'output> internal (step: Memory -> 'input -> 'output * Memory) =
    member internal _.Step = step

let private runFlow (workflow: Flow<'input, 'output>) memory input = workflow.Step memory input

type FlowBuilder() =
    member _.Return(value: 'output) : Flow<'input, 'output> =
        Flow(fun memory _ -> value, memory)

    member _.Bind(source: Flow<'input, 'a>, next: 'a -> Flow<'input, 'b>) : Flow<'input, 'b> =
        Flow(fun memory input ->
            let sourceMemory, nextMemory =
                match memory with
                | Empty -> Empty, Empty
                | Pair(sourceMemory, nextMemory) -> sourceMemory, nextMemory
                | Boxed _ -> failwith "Invalid flow memory"

            let a, sourceMemory' = runFlow source sourceMemory input
            let nextFlow = next a
            let b, nextMemory' = runFlow nextFlow nextMemory input
            b, Pair(sourceMemory', nextMemory'))

    member _.Delay(body: unit -> Flow<'input, 'output>) : Flow<'input, 'output> =
        Flow(fun memory input -> runFlow (body ()) memory input)

    member _.Run(workflow: Flow<'input, 'output>) : Flow<'input, 'output> = workflow

    member _.ReturnFrom(workflow: Flow<'input, 'output>) : Flow<'input, 'output> = workflow

let flow = FlowBuilder()

let input<'a> : Flow<'a, 'a> =
    Flow(fun memory value -> value, memory)

let previous (start: 'a) (value: 'a) : Flow<'input, 'a> =
    Flow(fun memory _ ->
        match memory with
        | Empty -> start, Boxed value
        | Boxed previous -> unbox<'a> previous, Boxed value
        | Pair _ -> failwith "Invalid previous memory")

let scan (folder: 'state -> 'value -> 'state) (start: 'state) (value: 'value) : Flow<'input, 'state> =
    Flow(fun memory _ ->
        let state =
            match memory with
            | Empty -> start
            | Boxed state -> unbox<'state> state
            | Pair _ -> failwith "Invalid scan memory"

        let state' = folder state value
        state', Boxed state')

let run (workflow: Flow<'input, 'output>) (inputs: 'input list) : 'output list =
    let rec loop memory outputs inputs =
        match inputs with
        | [] -> List.rev outputs
        | input :: rest ->
            let output, memory' = runFlow workflow memory input
            loop memory' (output :: outputs) rest

    loop Empty [] inputs

let selfEcho : Flow<int, int> =
    flow {
        let! x = input
        return x
    }

let selfPrevious : Flow<int, int> =
    flow {
        let! x = input
        let! p = previous 0 x
        return p
    }

let selfScan : Flow<int, int> =
    flow {
        let! x = input
        let! s = scan (+) 0 x
        return s
    }

let selfTwice : Flow<int, int * int> =
    flow {
        let! x = input
        let! a = selfPrevious
        let! b = selfPrevious
        return a, b
    }

let selfNested : Flow<int, int * int> =
    flow {
        let! x = input
        let! a = selfPrevious
        let! b =
            flow {
                let! y = input
                let! c = selfPrevious
                return c
            }
        return a, b
    }

let selfMixed : Flow<int, int option * string> =
    flow {
        let! x = input
        let! p = previous None (Some x)
        let! s = scan (fun (text: string) (n: int) -> text + string n) "" x
        return p, s
    }

let selfReentrant : Flow<int, int * int list> =
    flow {
        let! x = input
        let! p = previous 0 x
        let nested = run selfPrevious [x; x + 100]
        return p, nested
    }

let selfNull : Flow<int, string> =
    flow {
        let! x = input
        let! p = previous null (if x = 0 then null else "value")
        return p
    }

let selfReturnFrom : Flow<int, int> =
    flow {
        let! x = input
        return! flow { return x + 1 }
    }

do
    if run (previous 0 1) [(); (); ()] <> [0; 1; 1] then failwith "direct previous"
    if run (scan (+) 0 1) [(); (); ()] <> [1; 2; 3] then failwith "direct scan"

let badRun = run selfEcho ["x"]

do
    if run selfEcho [1; 2] <> [1; 2] then failwith "echo"
    if run selfPrevious [10; 20; 30] <> [0; 10; 20] then failwith "previous"
    if run selfScan [1; 2; 3] <> [1; 3; 6] then failwith "scan"
    if run selfTwice [10; 20; 30] <> [0, 0; 10, 10; 20, 20] then failwith "twice"
    if run selfNested [10; 20; 30] <> [0, 0; 10, 10; 20, 20] then failwith "nested"
    if run selfMixed [10; 20] <> [None, "10"; Some 10, "1020"] then failwith "mixed"
    if run selfReentrant [10; 20] <> [0, [0; 10]; 10, [0; 20]] then failwith "reentrant"
    if run selfNull [0; 1; 2] <> [null; null; "value"] then failwith "null"
    if run selfReturnFrom [1; 2] <> [2; 3] then failwith "return from"
