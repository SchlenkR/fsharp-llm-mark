module Solution

type Box() =
    member val Value : obj = null with get, set
    member val Has = false with get, set

type Ctx() =
    member val Cells = System.Collections.Generic.List<Box>() with get
    member val Index = 0 with get, set
    member this.Next() =
        let i = this.Index
        this.Index <- i + 1
        if i < this.Cells.Count then this.Cells[i]
        else
            let b = Box()
            this.Cells.Add b
            b

type Flow<'i, 'o> = 'i -> Ctx -> 'o

type FlowBuilder() =
    member _.Return(value: 'a) : Flow<'i, 'a> = fun _ _ -> value
    member _.ReturnFrom(f: Flow<'i, 'a>) : Flow<'i, 'a> = f
    member _.Bind(f: Flow<'i, 'a>, k: 'a -> Flow<'i, 'b>) : Flow<'i, 'b> =
        fun i ctx -> k (f i ctx) i ctx
    member _.BindReturn(f: Flow<'i, 'a>, g: 'a -> 'b) : Flow<'i, 'b> =
        fun i ctx -> g (f i ctx)
    member _.Zero() : Flow<'i, unit> = fun _ _ -> ()
    member _.Delay(body: unit -> Flow<'i, 'a>) : Flow<'i, 'a> =
        fun i ctx -> body () i ctx
    member _.Run(f: Flow<'i, 'a>) : Flow<'i, 'a> = f
    member _.Combine(first: Flow<'i, unit>, rest: Flow<'i, 'a>) : Flow<'i, 'a> =
        fun i ctx ->
            first i ctx
            rest i ctx
    member _.While(condition: unit -> bool, body: Flow<'i, unit>) : Flow<'i, unit> =
        fun i ctx ->
            while condition () do
                body i ctx
    member _.For(items: seq<'a>, body: 'a -> Flow<'i, unit>) : Flow<'i, unit> =
        fun i ctx ->
            for item in items do
                body item i ctx
    member _.TryWith(body: Flow<'i, 'a>, handler: exn -> Flow<'i, 'a>) : Flow<'i, 'a> =
        fun i ctx ->
            try body i ctx
            with e -> handler e i ctx
    member _.TryFinally(body: Flow<'i, 'a>, cleanup: unit -> unit) : Flow<'i, 'a> =
        fun i ctx ->
            try body i ctx
            finally cleanup ()
    member _.Using(resource: 'r when 'r :> System.IDisposable, body: 'r -> Flow<'i, 'a>) : Flow<'i, 'a> =
        fun i ctx ->
            use _ = resource
            body resource i ctx

let flow = FlowBuilder()

let input : Flow<'i, 'i> = fun i _ -> i

let previous (start: 'a) (value: 'a) : Flow<'i, 'a> =
    fun _ ctx ->
        let cell = ctx.Next ()
        if cell.Has then
            let before = cell.Value :?> 'a
            cell.Value <- box value
            before
        else
            cell.Value <- box value
            cell.Has <- true
            start

let scan (folder: 's -> 'a -> 's) (start: 's) (value: 'a) : Flow<'i, 's> =
    fun _ ctx ->
        let cell = ctx.Next ()
        if cell.Has then
            let state = cell.Value :?> 's
            let state' = folder state value
            cell.Value <- box state'
            state'
        else
            let state' = folder start value
            cell.Value <- box state'
            cell.Has <- true
            state'

let run (f: Flow<'i, 'o>) (inputs: 'i list) : 'o list =
    let ctx = Ctx()
    [ for i in inputs do
          ctx.Index <- 0
          yield f i ctx ]
