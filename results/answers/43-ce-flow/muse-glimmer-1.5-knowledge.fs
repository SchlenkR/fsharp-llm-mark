module Solution

type private StateNode() =
    member val mutable NextChildIndex = 0 with get, set
    member val Children = System.Collections.Generic.Dictionary<int, StateNode>()
    member val AllNodes = ResizeArray<StateNode>()
    member val mutable HasValue = false with get, set
    member val mutable Stored : obj = null with get, set

    member this.Allocate() =
        let idx = this.NextChildIndex
        this.NextChildIndex <- idx + 1
        match this.Children.TryGetValue(idx) with
        | true, child -> child
        | false, _ ->
            let child = StateNode()
            this.Children.[idx] <- child
            // Register in root's list via traversal is not possible here,
            // so store AllNodes on every node and share by reference
            // when created through Allocate from a node that has it.
            // Root initialization sets AllNodes; children inherit reference
            // through the field assignment below.
            child.AllNodes <- this.AllNodes
            this.AllNodes.Add(child)
            child

type Flow<'I, 'O> =
    { Eval : 'I -> StateNode -> 'O }

let input : Flow<'I, 'I> =
    { Eval = fun i _ -> i }

let previous (start : 'a) (value : 'a) : Flow<'I, 'a> =
    { Eval =
        fun _ state ->
            let node = state.Allocate()
            if not node.HasValue then
                node.HasValue <- true
                node.Stored <- box value
                start
            else
                let prev = unbox<'a> node.Stored
                node.Stored <- box value
                prev }

let scan (folder : 'a -> 'a -> 'a) (start : 'a) (value : 'a) : Flow<'I, 'a> =
    { Eval =
        fun _ state ->
            let node = state.Allocate()
            let newAcc =
                if not node.HasValue then
                    node.HasValue <- true
                    folder start value
                else
                    let acc = unbox<'a> node.Stored
                    folder acc value
            node.Stored <- box newAcc
            newAcc }

type FlowBuilder() =
    member _.Bind(flow : Flow<'I, 'a>, f : 'a -> Flow<'I, 'O>) : Flow<'I, 'O> =
        { Eval = fun i state -> (f (flow.Eval i state)).Eval i state }

    member _.Return(value : 'O) : Flow<'I, 'O> =
        { Eval = fun _ _ -> value }

    member _.ReturnFrom(flow : Flow<'I, 'O>) : Flow<'I, 'O> = flow

let flow = FlowBuilder()

let run (flow : Flow<'I, 'O>) (inputs : 'I list) : 'O list =
    let root = StateNode()
    root.AllNodes.Add(root)
    inputs
    |> List.map (fun i ->
        for node in root.AllNodes.ToArray() do
            node.NextChildIndex <- 0
        flow.Eval i root)
