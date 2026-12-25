module Solution

type Frame() =
    let mutable nextLine = 0
    let mutable children = System.Collections.Generic.List<Frame>()
    let mutable hasMemory = false
    let mutable memory : obj = null

    member internal _.Reset() =
        nextLine <- 0

    member internal _.NextChild() =
        let index = nextLine
        nextLine <- index + 1
        while children.Count <= index do
            children.Add(Frame())
        children.[index]

    member internal _.GetMemory() =
        hasMemory, memory

    member internal _.SetMemory(value : obj) =
        memory <- value
        hasMemory <- true

type internal Cell<'A>(value : 'A) =
    member _.Value = value

type Flow<'I,'O> = Frame -> 'I -> 'O

type FlowBuilder() =
    member _.Bind
        (source : Flow<'I,'A>,
         continuation : 'A -> Flow<'I,'B>) : Flow<'I,'B> =
        fun (frame : Frame) (input : 'I) ->
            let line = frame.NextChild()
            line.Reset()
            let value = source line input
            let rest = continuation value
            rest frame input

    member _.Return(value : 'O) : Flow<'I,'O> =
        fun (_ : Frame) (_ : 'I) -> value

let flow = FlowBuilder()

let input : Flow<'I,'I> =
    fun (_ : Frame) (value : 'I) -> value

let previous (start : 'A) (value : 'A) : Flow<'I,'A> =
    fun (frame : Frame) (_ : 'I) ->
        let hasMemory, oldMemory = frame.GetMemory()
        let old =
            if hasMemory then
                (unbox<Cell<'A>> oldMemory).Value
            else
                start
        frame.SetMemory(box (Cell<'A>(value)))
        old

let scan (folder : 'S -> 'V -> 'S) (start : 'S) (value : 'V) : Flow<'I,'S> =
    fun (frame : Frame) (_ : 'I) ->
        let hasMemory, oldMemory = frame.GetMemory()
        let state =
            if hasMemory then
                (unbox<Cell<'S>> oldMemory).Value
            else
                start
        let next = folder state value
        frame.SetMemory(box (Cell<'S>(next)))
        next

let run (flow : Flow<'I,'O>) (inputs : 'I list) : 'O list =
    let frame = Frame()
    let rec loop (remaining : 'I list) (acc : 'O list) : 'O list =
        match remaining with
        | [] -> List.rev acc
        | current :: rest ->
            frame.Reset()
            let output = flow frame current
            loop rest (output :: acc)
    loop inputs []
