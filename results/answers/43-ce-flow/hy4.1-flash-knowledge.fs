module Solution

open System
open System.Collections.Generic
open System.Runtime.CompilerServices

type internal Node =
    abstract member Init: unit -> obj
    abstract member Step: obj * obj * Dictionary<Node, obj> -> obj * obj
    abstract member Parents: Node list
    abstract member WithParents: Node list -> Node

type internal FuncNode<'In, 'Out>
    (
        parents: Node list,
        init: unit -> obj,
        step: 'In -> obj -> (int -> obj) -> 'Out * obj,
        factory: Node list -> FuncNode<'In, 'Out>
    ) =
    interface Node with
        member _.Init() = init ()
        member _.Step(inputBox, state, values) =
            let get index = values.[parents.[index]]
            let output, nextState = step (unbox<'In> inputBox) state get
            box output, nextState
        member _.Parents = parents
        member _.WithParents(newParents) = factory newParents :> Node

type private NodeComparer() =
    interface IEqualityComparer<Node> with
        member _.Equals(x, y) = Object.ReferenceEquals(x, y)
        member _.GetHashCode(x) = RuntimeHelpers.GetHashCode(x)

let private nodeComparer = NodeComparer() :> IEqualityComparer<Node>

let private emptySet () = HashSet<Node>(nodeComparer)

let private newSet (nodes: seq<Node>) = HashSet<Node>(nodes, nodeComparer)

let private unionSets (first: HashSet<Node>) (second: HashSet<Node>) =
    let result = HashSet<Node>(first, nodeComparer)
    for node in second do
        result.Add(node) |> ignore
    result

let private cloneOwned (owned: HashSet<Node>) (root: Node) : Node * HashSet<Node> =
    let clones = Dictionary<Node, Node>(owned.Count, nodeComparer)
    let rec clone (node: Node) : Node =
        match clones.TryGetValue(node) with
        | true, existing -> existing
        | false, _ ->
            let parents =
                node.Parents
                |> List.map (fun parent ->
                    if owned.Contains(parent) then clone parent else parent)
            let copy = node.WithParents(parents)
            clones.[node] <- copy
            copy
    let clonedRoot = clone root
    clonedRoot, newSet clones.Values

let private makeNode<'In, 'Out>
    (parents: Node list)
    (ownedNodes: seq<Node>)
    (init: unit -> obj)
    (step: 'In -> obj -> (int -> obj) -> 'Out * obj)
    : Node * HashSet<Node> =
    let rec factory (newParents: Node list) : FuncNode<'In, 'Out> =
        FuncNode<'In, 'Out>(newParents, init, step, factory)
    let root = factory parents :> Node
    let owned = newSet ownedNodes
    owned.Add(root) |> ignore
    root, owned

[<NoEquality; NoComparison>]
type Flow<'In, 'Out> =
    private
        { Root: Node
          Owned: HashSet<Node>
          IsBound: bool }

    static member internal EmptyOwned() = HashSet<Node>(nodeComparer)

    static member internal ParentOwned<'T> (flow: Flow<'In, 'T>) : HashSet<Node> =
        if flow.IsBound then Flow<'In, 'T>.EmptyOwned() else flow.Owned

    static member internal Create<'T>
        (parents: Node list)
        (ownedNodes: seq<Node>)
        (init: unit -> obj)
        (step: 'In -> obj -> (int -> obj) -> 'T * obj)
        : Flow<'In, 'T> =
        let root, owned = makeNode<'In, 'T> parents ownedNodes init step
        { Root = root; Owned = owned; IsBound = false }

    static member internal Constant<'T> (value: 'T) : Flow<'In, 'T> =
        Flow<'In, 'T>.Create [] (Flow<'In, 'T>.EmptyOwned()) (fun () -> box ())
            (fun (_: 'In) state _ -> value, state)

    static member internal Lift1<'A, 'B>
        (op: 'A -> 'B)
        (signal: Flow<'In, 'A>)
        : Flow<'In, 'B> =
        let owned = Flow<'In, 'A>.ParentOwned signal
        Flow<'In, 'B>.Create [signal.Root] owned (fun () -> box ())
            (fun (_: 'In) state get -> op (unbox<'A> (get 0)), state)

    static member internal Lift2<'A, 'B, 'C>
        (op: 'A -> 'B -> 'C)
        (left: Flow<'In, 'A>)
        (right: Flow<'In, 'B>)
        : Flow<'In, 'C> =
        let owned =
            unionSets
                (Flow<'In, 'A>.ParentOwned left)
                (Flow<'In, 'B>.ParentOwned right)
        Flow<'In, 'C>.Create [left.Root; right.Root] owned (fun () -> box ())
            (fun (_: 'In) state get ->
                let a = unbox<'A> (get 0)
                let b = unbox<'B> (get 1)
                op a b, state)

    static member internal Lift3<'A, 'B, 'C, 'Result>
        (op: 'A -> 'B -> 'C -> 'Result)
        (first: Flow<'In, 'A>)
        (second: Flow<'In, 'B>)
        (third: Flow<'In, 'C>)
        : Flow<'In, 'Result> =
        let owned =
            unionSets
                (unionSets
                    (Flow<'In, 'A>.ParentOwned first)
                    (Flow<'In, 'B>.ParentOwned second))
                (Flow<'In, 'C>.ParentOwned third)
        Flow<'In, 'Result>.Create [first.Root; second.Root; third.Root] owned (fun () -> box ())
            (fun (_: 'In) state get ->
                let a = unbox<'A> (get 0)
                let b = unbox<'B> (get 1)
                let c = unbox<'C> (get 2)
                op a b c, state)

    static member internal Lift4<'A, 'B, 'C, 'D, 'Result>
        (op: 'A -> 'B -> 'C -> 'D -> 'Result)
        (first: Flow<'In, 'A>)
        (second: Flow<'In, 'B>)
        (third: Flow<'In, 'C>)
        (fourth: Flow<'In, 'D>)
        : Flow<'In, 'Result> =
        let owned =
            unionSets
                (unionSets
                    (unionSets
                        (Flow<'In, 'A>.ParentOwned first)
                        (Flow<'In, 'B>.ParentOwned second))
                    (Flow<'In, 'C>.ParentOwned third))
                (Flow<'In, 'D>.ParentOwned fourth)
        Flow<'In, 'Result>.Create [first.Root; second.Root; third.Root; fourth.Root] owned (fun () -> box ())
            (fun (_: 'In) state get ->
                let a = unbox<'A> (get 0)
                let b = unbox<'B> (get 1)
                let c = unbox<'C> (get 2)
                let d = unbox<'D> (get 3)
                op a b c d, state)

    static member inline (~-) (signal: Flow<'In, ^A>) : Flow<'In, ^B>
        when ^A : (static member (~-) : ^A -> ^B) =
        Flow<'In, ^B>.Lift1 (~-) signal

    static member inline (+)
        (left: Flow<'In, ^A>, right: Flow<'In, ^B>) : Flow<'In, ^C>
        when ^A : (static member (+) : ^A * ^B -> ^C) =
        Flow<'In, ^C>.Lift2 (+) left right

    static member inline (+)
        (left: Flow<'In, ^A>, right: ^B) : Flow<'In, ^C>
        when ^A : (static member (+) : ^A * ^B -> ^C) =
        Flow<'In, ^C>.Lift2 (+) left (Flow<'In, ^B>.Constant right)

    static member inline (+)
        (left: ^A, right: Flow<'In, ^B>) : Flow<'In, ^C>
        when ^A : (static member (+) : ^A * ^B -> ^C) =
        Flow<'In, ^C>.Lift2 (+) (Flow<'In, ^A>.Constant left) right

    static member inline (-)
        (left: Flow<'In, ^A>, right: Flow<'In, ^B>) : Flow<'In, ^C>
        when ^A : (static member (-) : ^A * ^B -> ^C) =
        Flow<'In, ^C>.Lift2 (-) left right

    static member inline (-)
        (left: Flow<'In, ^A>, right: ^B) : Flow<'In, ^C>
        when ^A : (static member (-) : ^A * ^B -> ^C) =
        Flow<'In, ^C>.Lift2 (-) left (Flow<'In, ^B>.Constant right)

    static member inline (-)
        (left: ^A, right: Flow<'In, ^B>) : Flow<'In, ^C>
        when ^A : (static member (-) : ^A * ^B -> ^C) =
        Flow<'In, ^C>.Lift2 (-) (Flow<'In, ^A>.Constant left) right

    static member inline (*)
        (left: Flow<'In, ^A>, right: Flow<'In, ^B>) : Flow<'In, ^C>
        when ^A : (static member (*) : ^A * ^B -> ^C) =
        Flow<'In, ^C>.Lift2 (*) left right

    static member inline (*)
        (left: Flow<'In, ^A>, right: ^B) : Flow<'In, ^C>
        when ^A : (static member (*) : ^A * ^B -> ^C) =
        Flow<'In, ^C>.Lift2 (*) left (Flow<'In, ^B>.Constant right)

    static member inline (*)
        (left: ^A, right: Flow<'In, ^B>) : Flow<'In, ^C>
        when ^A : (static member (*) : ^A * ^B -> ^C) =
        Flow<'In, ^C>.Lift2 (*) (Flow<'In, ^A>.Constant left) right

    static member inline (/)
        (left: Flow<'In, ^A>, right: Flow<'In, ^B>) : Flow<'In, ^C>
        when ^A : (static member (/) : ^A * ^B -> ^C) =
        Flow<'In, ^C>.Lift2 (/) left right

    static member inline (/)
        (left: Flow<'In, ^A>, right: ^B) : Flow<'In, ^C>
        when ^A : (static member (/) : ^A * ^B -> ^C) =
        Flow<'In, ^C>.Lift2 (/) left (Flow<'In, ^B>.Constant right)

    static member inline (/)
        (left: ^A, right: Flow<'In, ^B>) : Flow<'In, ^C>
        when ^A : (static member (/) : ^A * ^B -> ^C) =
        Flow<'In, ^C>.Lift2 (/) (Flow<'In, ^A>.Constant left) right

    static member inline (%)
        (left: Flow<'In, ^A>, right: Flow<'In, ^B>) : Flow<'In, ^C>
        when ^A : (static member (%) : ^A * ^B -> ^C) =
        Flow<'In, ^C>.Lift2 (%) left right

    static member inline (%)
        (left: Flow<'In, ^A>, right: ^B) : Flow<'In, ^C>
        when ^A : (static member (%) : ^A * ^B -> ^C) =
        Flow<'In, ^C>.Lift2 (%) left (Flow<'In, ^B>.Constant right)

    static member inline (%)
        (left: ^A, right: Flow<'In, ^B>) : Flow<'In, ^C>
        when ^A : (static member (%) : ^A * ^B -> ^C) =
        Flow<'In, ^C>.Lift2 (%) (Flow<'In, ^A>.Constant left) right

    static member inline (<)
        (left: Flow<'In, ^A>, right: Flow<'In, ^B>) : Flow<'In, bool>
        when ^A : (static member (<) : ^A * ^B -> bool) =
        Flow<'In, bool>.Lift2 (<) left right

    static member inline (<)
        (left: Flow<'In, ^A>, right: ^B) : Flow<'In, bool>
        when ^A : (static member (<) : ^A * ^B -> bool) =
        Flow<'In, bool>.Lift2 (<) left (Flow<'In, ^B>.Constant right)

    static member inline (<)
        (left: ^A, right: Flow<'In, ^B>) : Flow<'In, bool>
        when ^A : (static member (<) : ^A * ^B -> bool) =
        Flow<'In, bool>.Lift2 (<) (Flow<'In, ^A>.Constant left) right

    static member inline (<=)
        (left: Flow<'In, ^A>, right: Flow<'In, ^B>) : Flow<'In, bool>
        when ^A : (static member (<=) : ^A * ^B -> bool) =
        Flow<'In, bool>.Lift2 (<=) left right

    static member inline (<=)
        (left: Flow<'In, ^A>, right: ^B) : Flow<'In, bool>
        when ^A : (static member (<=) : ^A * ^B -> bool) =
        Flow<'In, bool>.Lift2 (<=) left (Flow<'In, ^B>.Constant right)

    static member inline (<=)
        (left: ^A, right: Flow<'In, ^B>) : Flow<'In, bool>
        when ^A : (static member (<=) : ^A * ^B -> bool) =
        Flow<'In, bool>.Lift2 (<=) (Flow<'In, ^A>.Constant left) right

    static member inline (>)
        (left: Flow<'In, ^A>, right: Flow<'In, ^B>) : Flow<'In, bool>
        when ^A : (static member (>) : ^A * ^B -> bool) =
        Flow<'In, bool>.Lift2 (>) left right

    static member inline (>)
        (left: Flow<'In, ^A>, right: ^B) : Flow<'In, bool>
        when ^A : (static member (>) : ^A * ^B -> bool) =
        Flow<'In, bool>.Lift2 (>) left (Flow<'In, ^B>.Constant right)

    static member inline (>)
        (left: ^A, right: Flow<'In, ^B>) : Flow<'In, bool>
        when ^A : (static member (>) : ^A * ^B -> bool) =
        Flow<'In, bool>.Lift2 (>) (Flow<'In, ^A>.Constant left) right

    static member inline (>=)
        (left: Flow<'In, ^A>, right: Flow<'In, ^B>) : Flow<'In, bool>
        when ^A : (static member (>=) : ^A * ^B -> bool) =
        Flow<'In, bool>.Lift2 (>=) left right

    static member inline (>=)
        (left: Flow<'In, ^A>, right: ^B) : Flow<'In, bool>
        when ^A : (static member (>=) : ^A * ^B -> bool) =
        Flow<'In, bool>.Lift2 (>=) left (Flow<'In, ^B>.Constant right)

    static member inline (>=)
        (left: ^A, right: Flow<'In, ^B>) : Flow<'In, bool>
        when ^A : (static member (>=) : ^A * ^B -> bool) =
        Flow<'In, bool>.Lift2 (>=) (Flow<'In, ^A>.Constant left) right

let input<'In> : Flow<'In, 'In> =
    Flow<'In, 'In>.Create [] (Flow<'In, 'In>.EmptyOwned()) (fun () -> box ())
        (fun (value: 'In) state _ -> value, state)

let previous (start: 'T) (signal: Flow<'In, 'T>) : Flow<'In, 'T> =
    let owned = Flow<'In, 'T>.ParentOwned signal
    Flow<'In, 'T>.Create [signal.Root] owned (fun () -> box start)
        (fun (_: 'In) state get ->
            let last = unbox<'T> state
            let current = unbox<'T> (get 0)
            last, box current)

let scan (folder: 'State -> 'Value -> 'State) (start: 'State) (signal: Flow<'In, 'Value>) : Flow<'In, 'State> =
    let owned = Flow<'In, 'Value>.ParentOwned signal
    Flow<'In, 'State>.Create [signal.Root] owned (fun () -> box start)
        (fun (_: 'In) state get ->
            let currentState = unbox<'State> state
            let currentValue = unbox<'Value> (get 0)
            let nextState = folder currentState currentValue
            nextState, box nextState)

type FlowBuilder() =
    member _.Bind(source: Flow<'In, 'A>, body: Flow<'In, 'A> -> Flow<'In, 'B>) : Flow<'In, 'B> =
        let boundRoot, boundOwned = cloneOwned source.Owned source.Root
        let bound = { Root = boundRoot; Owned = boundOwned; IsBound = true }
        let result = body bound
        let owned = unionSets result.Owned boundOwned
        { Root = result.Root; Owned = owned; IsBound = false }

    member _.Return(signal: Flow<'In, 'Out>) : Flow<'In, 'Out> =
        { signal with IsBound = false }

    member _.Return(value: Flow<'In, 'A> * Flow<'In, 'B>) : Flow<'In, 'A * 'B> =
        let a, b = value
        Flow<'In, 'A * 'B>.Lift2 (fun x y -> x, y) a b

    member _.Return(value: Flow<'In, 'A> * 'B) : Flow<'In, 'A * 'B> =
        let a, b = value
        Flow<'In, 'A * 'B>.Lift2 (fun x y -> x, y) a (Flow<'In, 'B>.Constant b)

    member _.Return(value: 'A * Flow<'In, 'B>) : Flow<'In, 'A * 'B> =
        let a, b = value
        Flow<'In, 'A * 'B>.Lift2 (fun x y -> x, y) (Flow<'In, 'A>.Constant a) b

    member _.Return(value: Flow<'In, 'A> * Flow<'In, 'B> * Flow<'In, 'C>) : Flow<'In, 'A * 'B * 'C> =
        let a, b, c = value
        Flow<'In, 'A * 'B * 'C>.Lift3 (fun x y z -> x, y, z) a b c

    member _.Return(value: Flow<'In, 'A> * Flow<'In, 'B> * 'C) : Flow<'In, 'A * 'B * 'C> =
        let a, b, c = value
        Flow<'In, 'A * 'B * 'C>.Lift3 (fun x y z -> x, y, z) a b (Flow<'In, 'C>.Constant c)

    member _.Return(value: Flow<'In, 'A> * 'B * Flow<'In, 'C>) : Flow<'In, 'A * 'B * 'C> =
        let a, b, c = value
        Flow<'In, 'A * 'B * 'C>.Lift3 (fun x y z -> x, y, z) a (Flow<'In, 'B>.Constant b) c

    member _.Return(value: 'A * Flow<'In, 'B> * Flow<'In, 'C>) : Flow<'In, 'A * 'B * 'C> =
        let a, b, c = value
        Flow<'In, 'A * 'B * 'C>.Lift3 (fun x y z -> x, y, z) (Flow<'In, 'A>.Constant a) b c

    member _.Return(value: Flow<'In, 'A> * 'B * 'C) : Flow<'In, 'A * 'B * 'C> =
        let a, b, c = value
        Flow<'In, 'A * 'B * 'C>.Lift3 (fun x y z -> x, y, z) a (Flow<'In, 'B>.Constant b) (Flow<'In, 'C>.Constant c)

    member _.Return(value: 'A * Flow<'In, 'B> * 'C) : Flow<'In, 'A * 'B * 'C> =
        let a, b, c = value
        Flow<'In, 'A * 'B * 'C>.Lift3 (fun x y z -> x, y, z) (Flow<'In, 'A>.Constant a) b (Flow<'In, 'C>.Constant c)

    member _.Return(value: 'A * 'B * Flow<'In, 'C>) : Flow<'In, 'A * 'B * 'C> =
        let a, b, c = value
        Flow<'In, 'A * 'B * 'C>.Lift3 (fun x y z -> x, y, z) (Flow<'In, 'A>.Constant a) (Flow<'In, 'B>.Constant b) c

    member _.Return(value: Flow<'In, 'A> * Flow<'In, 'B> * Flow<'In, 'C> * Flow<'In, 'D>) : Flow<'In, 'A * 'B * 'C * 'D> =
        let a, b, c, d = value
        Flow<'In, 'A * 'B * 'C * 'D>.Lift4 (fun w x y z -> w, x, y, z) a b c d

    member _.Return(value: 'Out) : Flow<'In, 'Out> =
        Flow<'In, 'Out>.Constant value

let flow = FlowBuilder()

let run (flow: Flow<'In, 'Out>) (inputs: 'In list) : 'Out list =
    let states = Dictionary<Node, obj>(nodeComparer)
    let current = Dictionary<Node, obj>(nodeComparer)
    let rec evaluate (node: Node) (inputBox: obj) : obj =
        match current.TryGetValue(node) with
        | true, value -> value
        | false, _ ->
            for parent in node.Parents do
                evaluate parent inputBox |> ignore
            let state =
                match states.TryGetValue(node) with
                | true, oldState -> oldState
                | false, _ ->
                    let initial = node.Init()
                    states.[node] <- initial
                    initial
            let output, nextState = node.Step(inputBox, state, current)
            states.[node] <- nextState
            current.[node] <- output
            output
    inputs
    |> List.map (fun inputValue ->
        current.Clear()
        let inputBox = box inputValue
        unbox<'Out> (evaluate flow.Root inputBox))
