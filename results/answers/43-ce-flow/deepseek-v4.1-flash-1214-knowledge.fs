module Solution

type Env = {
    Cells: ResizeArray<obj>
    mutable Counter: int
}

type Flow<'i, 'o> = Env -> 'i -> 'o

let input<'i> = fun (_: Env) (x: 'i) -> x

let previous (start: 'a) (value: 'a) : Flow<'i, 'a> =
    fun env _ ->
        let idx = env.Counter
        env.Counter <- idx + 1
        let cell =
            if idx < env.Cells.Count then
                env.Cells.[idx]
            else
                let c = box start
                env.Cells.Add(c)
                c
        let prev = unbox<'a> cell
        env.Cells.[idx] <- box value
        prev

let scan (folder: 's -> 'a -> 's) (start: 's) (value: 'a) : Flow<'i, 's> =
    fun env _ ->
        let idx = env.Counter
        env.Counter <- idx + 1
        let cell =
            if idx < env.Cells.Count then
                env.Cells.[idx]
            else
                let c = box start
                env.Cells.Add(c)
                c
        let state = unbox<'s> cell
        let newState = folder state value
        env.Cells.[idx] <- box newState
        newState

let bind (f: Flow<'i, 'a>) (cont: 'a -> Flow<'i, 'o>) : Flow<'i, 'o> =
    fun env input ->
        let a = f env input
        let g = cont a
        g env input

let run (flow: Flow<'i, 'o>) (inputs: 'i list) : 'o list =
    let env = { Cells = ResizeArray(); Counter = 0 }
    inputs |> List.map (fun input ->
        env.Counter <- 0
        flow env input)

type FlowBuilder() =
    member _.Bind<'i, 'a, 'o>(f: Flow<'i, 'a>, cont: 'a -> Flow<'i, 'o>) : Flow<'i, 'o> =
        bind f cont
    member _.Return<'i, 'o>(x: 'o) : Flow<'i, 'o> =
        fun _ _ -> x
    member _.ReturnFrom<'i, 'o>(f: Flow<'i, 'o>) : Flow<'i, 'o> =
        f

let flow = FlowBuilder()
