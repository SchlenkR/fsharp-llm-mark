module Solution

open System.Collections.Generic

/// Builds a hash index of the second source of a join: key -> elements in source order.
let private buildIndex (innerKey: 'Inner -> 'Key) (inner: seq<'Inner>) : Dictionary<'Key, ResizeArray<'Inner>> =
    let index = Dictionary<'Key, ResizeArray<'Inner>>()
    for i in inner do
        let k = innerKey i
        match index.TryGetValue k with
        | true, bucket -> bucket.Add i
        | false, _ -> index[k] <- ResizeArray [| i |]
    index

/// Builder of the `table { ... }` computation expression for reports over data in memory.
type TableBuilder() =

    /// The value of a single row at the start of a block.
    member _.Yield(value: 'T) : 'T list = [ value ]

    /// The `for item in source do` line: every element of the source becomes a row.
    member _.For(source: seq<'T>, body: 'T -> 'R list) : 'R list =
        [ for x in source do
            yield! body x ]

    /// A block always evaluates to an F# list.
    member _.Run(state: seq<'T>) : 'T list = List.ofSeq state

    /// The value of an empty block or of a missing `else` branch.
    member _.Zero() : 'T list = []

    /// Keeps the rows for which the condition holds.
    [<CustomOperation("where", MaintainsVariableSpace = true)>]
    member _.Where(state: seq<'T>, [<ProjectionParameter>] predicate: 'T -> bool) : 'T list =
        [ for x in state do
            if predicate x then
                yield x ]

    /// Sorts ascending; rows with equal keys keep their order.
    [<CustomOperation("sortBy", MaintainsVariableSpace = true)>]
    member _.SortBy(state: seq<'T>, [<ProjectionParameter>] key: 'T -> 'Key) : 'T list =
        state |> List.ofSeq |> List.sortBy key

    /// Keeps at most the first `count` rows.
    [<CustomOperation("take", MaintainsVariableSpace = true)>]
    member _.Take(state: seq<'T>, count: int) : 'T list =
        state |> Seq.truncate count |> List.ofSeq

    /// Ends the block: the list of the values.
    [<CustomOperation("select", MaintainsVariableSpace = true)>]
    member _.Select(state: seq<'T>, [<ProjectionParameter>] selector: 'T -> 'R) : 'R list =
        [ for x in state do
            yield selector x ]

    /// Inner join: every row is combined with every matching element of the second source.
    [<CustomOperation("join", MaintainsVariableSpace = true, IsLikeJoin = true, JoinConditionWord = "on")>]
    member _.Join(outer: seq<'Outer>, inner: seq<'Inner>,
                  outerKey: 'Outer -> 'Key, innerKey: 'Inner -> 'Key,
                  resultSelector: 'Outer -> 'Inner -> 'R) : 'R list =
        let index = buildIndex innerKey inner
        [ for o in outer do
            match index.TryGetValue (outerKey o) with
            | true, bucket ->
                for i in bucket do
                    yield resultSelector o i
            | false, _ -> () ]

    /// Left outer join: a row without a match stays once, with None.
    [<CustomOperation("leftJoin", MaintainsVariableSpace = true, IsLikeJoin = true, JoinConditionWord = "on")>]
    member _.LeftJoin(outer: seq<'Outer>, inner: seq<'Inner>,
                      outerKey: 'Outer -> 'Key, innerKey: 'Inner -> 'Key,
                      resultSelector: 'Outer -> 'Inner option -> 'R) : 'R list =
        let index = buildIndex innerKey inner
        [ for o in outer do
            match index.TryGetValue (outerKey o) with
            | true, bucket ->
                for i in bucket do
                    yield resultSelector o (Some i)
            | false, _ -> yield resultSelector o None ]

/// The computation expression.
let table = TableBuilder()
