module Solution

open System
open System.Collections
open System.Collections.Generic

/// Hash index of the right source by join key, preserving the order of that
/// source within each key group. Runs in linear time.
let private indexBy (keyOf: 'v -> 'k) (source: seq<'v>) : Dictionary<'k, 'v list> =
    let groups = Dictionary<'k, ResizeArray<'v>>(HashIdentity.Structural)
    for item in source do
        let key = keyOf item
        match groups.TryGetValue key with
        | true, bucket -> bucket.Add item
        | false, _ ->
            let bucket = ResizeArray<'v>()
            bucket.Add item
            groups.[key] <- bucket
    let index = Dictionary<'k, 'v list>(groups.Count, HashIdentity.Structural)
    for KeyValue (key, bucket) in groups do
        index.[key] <- List.ofSeq bucket
    index

/// Join rows of the left source with matching elements of the right source,
/// preserving left-row order and the order of matches in the right source.
/// With isLeft = true, rows without matches stay once with None.
let private joinRows (left: 'a list) (right: seq<'b>) (leftKey: 'a -> 'k) (rightKey: 'b -> 'k) (combine: 'a -> 'b option -> 'c) (isLeft: bool) : 'c list =
    let index = indexBy rightKey right
    [ for row in left do
        let key = leftKey row
        match index.TryGetValue key with
        | true, matches ->
            for item in matches do
                yield combine row (Some item)
        | false, _ ->
            if isLeft then yield combine row None ]

/// An operation transforming a list of boxed variable-space rows.
type private RowOp = obj list -> obj list

/// State local to a single execution of a table block. Created inside Delay.
type private Context() =
    let mutable source : obj list option = None
    let mutable operations : RowOp list = []
    let mutable projection : (obj -> obj) option = None
    member _.Source with get() = source and set v = source <- v
    member _.AddOperation(op: RowOp) = operations <- op :: operations
    member _.Operations = List.rev operations
    member _.Projection with get() = projection and set v = projection <- v

/// A seq<'a> carrying the context of the block it came from. IsLikeJoin
/// requires the state type to be seq<'a>, so this subtype lets that state
/// carry the block context too.
type private Tagged<'a>(values: 'a list, context: Context) =
    member _.Values = values
    member _.Context = context
    interface IEnumerable<'a> with
        member _.GetEnumerator() : IEnumerator<'a> = (values :> seq<'a>).GetEnumerator()
    interface IEnumerable with
        member _.GetEnumerator() : IEnumerator = (values :> seq<'a>).GetEnumerator() :> IEnumerator

type TableBuilder() =
    let context = Context()

    member _.Yield(_: 'a) : 'a list = []

    member _.Zero() : 'a list = []

    member _.Return(_: 'a) : 'a list = []

    member _.Combine(_: 'a list, _: 'a list) : 'a list = []

    member _.Source(items: seq<'a>) : seq<'a> =
        match items with
        | :? Tagged<'a> -> items
        | _ -> Tagged(Seq.toList items, context) :> seq<'a>

    member _.For(_: seq<'a>, _: 'a -> 'b list) : 'b list = []

    member _.Delay(body: unit -> 'a list) : 'a list =
        body ()

    member _.Run(result: 'a list) : 'a list =
        match context.Source with
        | Some rows ->
            let mutable current = rows
            for op in context.Operations do
                current <- op current
            match context.Projection with
            | Some project -> [ for row in current -> project row ]
            | None -> current :?> 'a list
        | None -> result

    [<CustomOperation("where", MaintainsVariableSpace = true)>]
    member _.Where(state: seq<'a>, [<ProjectionParameter>] pred: 'a -> bool) : seq<'a> =
        state

    [<CustomOperation("join", IsLikeJoin = true, MaintainsVariableSpace = true, JoinConditionWord = "on")>]
    member _.Join(state: seq<'a>, other: seq<'b>, leftKey: 'a -> 'k, rightKey: 'b -> 'k, selector: 'a -> 'b -> 'c) : seq<'c> =
        ignore (state, other, leftKey, rightKey, selector)
        Seq.empty

    [<CustomOperation("leftJoin", IsLikeJoin = true, MaintainsVariableSpace = true, JoinConditionWord = "on")>]
    member _.LeftJoin(state: seq<'a>, other: seq<'b>, leftKey: 'a -> 'k, rightKey: 'b -> 'k, selector: 'a -> 'b option -> 'c) : seq<'c> =
        ignore (state, other, leftKey, rightKey, selector)
        Seq.empty

    [<CustomOperation("sortBy", MaintainsVariableSpace = true)>]
    member _.SortBy(state: seq<'a>, [<ProjectionParameter>] key: 'a -> 'k) : seq<'a> =
        state

    [<CustomOperation("take", MaintainsVariableSpace = true)>]
    member _.Take(state: seq<'a>, count: int) : seq<'a> =
        state

    [<CustomOperation("select")>]
    member _.Select(state: seq<'a>, [<ProjectionParameter>] value: 'a -> 'b) : 'b list =
        []

let table = TableBuilder()
