module Solution

open System.Collections.Generic

type Table<'T> = private { Rows: 'T list; IsZero: bool }

let private mkTable (rows: 'T list) : Table<'T> =
    { Rows = rows; IsZero = false }

let private zeroTable<'T> () : Table<'T> =
    { Rows = []; IsZero = true }

let private buildIndex<'Inner, 'Key when 'Key : equality>
    (inner: seq<'Inner>)
    (innerKey: 'Inner -> 'Key)
    : Dictionary<'Key, ResizeArray<'Inner>> =
    let index = Dictionary<'Key, ResizeArray<'Inner>>()
    for item in inner do
        let key = innerKey item
        let mutable bucket = Unchecked.defaultof<ResizeArray<'Inner>>
        if index.TryGetValue(key) then
            bucket.Add item
        else
            let fresh = ResizeArray<'Inner>()
            fresh.Add item
            index.Add(key, fresh)
    index

let private innerJoinRows<'State, 'Inner, 'Key, 'Result when 'Key : equality>
    (rows: 'State list)
    (inner: seq<'Inner>)
    (outerKey: 'State -> 'Key)
    (innerKey: 'Inner -> 'Key)
    (resultSelector: 'State -> 'Inner -> 'Result)
    : 'Result list =
    let index = buildIndex inner innerKey
    [
        for row in rows do
            let key = outerKey row
            let mutable bucket = Unchecked.defaultof<ResizeArray<'Inner>>
            if index.TryGetValue(key) then
                for item in bucket do
                    yield resultSelector row item
    ]

let private leftJoinRows<'State, 'Inner, 'Key, 'Result when 'Key : equality>
    (rows: 'State list)
    (inner: seq<'Inner>)
    (outerKey: 'State -> 'Key)
    (innerKey: 'Inner -> 'Key)
    (resultSelector: 'State -> 'Inner option -> 'Result)
    : 'Result list =
    let index = buildIndex inner innerKey
    [
        for row in rows do
            let key = outerKey row
            let mutable bucket = Unchecked.defaultof<ResizeArray<'Inner>>
            if index.TryGetValue(key) then
                for item in bucket do
                    yield resultSelector row (Some item)
            else
                yield resultSelector row None
    ]

let private stableSortBy<'T, 'Key when 'Key : comparison>
    (keySelector: 'T -> 'Key)
    (rows: 'T list)
    : 'T list =
    let indexed =
        rows
        |> List.mapi (fun index row -> index, row, keySelector row)
        |> List.toArray
    Array.sortInPlaceWith
        (fun (index1, _, key1) (index2, _, key2) ->
            let comparison = compare key1 key2
            if comparison <> 0 then comparison else compare index1 index2)
        indexed
    indexed
    |> Array.map (fun (_, row, _) -> row)
    |> Array.toList

type TableBuilder() =
    member _.Run(table: Table<'T>) : 'T list =
        table.Rows

    member _.Yield(value: 'T) : Table<'T> =
        mkTable [ value ]

    member _.Return(value: 'T) : Table<'T> =
        mkTable [ value ]

    member _.Zero<'T>() : Table<'T> =
        zeroTable()

    member _.Bind(source: Table<'T>, f: 'T -> Table<'U>) : Table<'U> =
        if source.IsZero then
            zeroTable()
        else
            mkTable (source.Rows |> List.collect (fun value -> (f value).Rows))

    member _.Combine(first: Table<'T>, second: Table<'T>) : Table<'T> =
        if first.IsZero && second.IsZero then
            zeroTable()
        else
            mkTable (first.Rows @ second.Rows)

    member _.Delay(f: unit -> Table<'T>) : Table<'T> =
        f()

    member _.For(source: seq<'T>, body: 'T -> Table<'T>) : Table<'T> =
        let items = source |> Seq.toList
        let bodyTables = items |> List.map body
        if bodyTables |> List.forall (fun t -> t.IsZero) then
            mkTable items
        else
            mkTable (bodyTables |> List.collect (fun t -> t.Rows))

    [<CustomOperation("where", MaintainsVariableSpace = true)>]
    member _.Where(source: Table<'T>, [<ProjectionParameter>] predicate: 'T -> bool) : Table<'T> =
        mkTable (List.filter predicate source.Rows)

    [<CustomOperation("sortBy", MaintainsVariableSpace = true)>]
    member _.SortBy<'T, 'Key when 'Key : comparison>
        (source: Table<'T>, [<ProjectionParameter>] keySelector: 'T -> 'Key)
        : Table<'T> =
        mkTable (stableSortBy keySelector source.Rows)

    [<CustomOperation("take", MaintainsVariableSpace = true)>]
    member _.Take(source: Table<'T>, count: int) : Table<'T> =
        if count <= 0 then
            mkTable []
        else
            mkTable (List.truncate count source.Rows)

    [<CustomOperation("join", MaintainsVariableSpaceUsingBind = true, JoinConditionWord = "on")>]
    member _.Join<'State, 'Inner, 'Key, 'Result when 'Key : equality>
        (source: Table<'State>,
         inner: seq<'Inner>,
         [<ProjectionParameter>] outerKey: 'State -> 'Key,
         [<ProjectionParameter>] innerKey: 'Inner -> 'Key,
         [<ProjectionParameter>] resultSelector: 'State -> 'Inner -> 'Result)
        : Table<'Result> =
        mkTable (innerJoinRows source.Rows inner outerKey innerKey resultSelector)

    [<CustomOperation("leftJoin", MaintainsVariableSpaceUsingBind = true, JoinConditionWord = "on")>]
    member _.LeftJoin<'State, 'Inner, 'Key, 'Result when 'Key : equality>
        (source: Table<'State>,
         inner: seq<'Inner>,
         [<ProjectionParameter>] outerKey: 'State -> 'Key,
         [<ProjectionParameter>] innerKey: 'Inner -> 'Key,
         [<ProjectionParameter>] resultSelector: 'State -> 'Inner option -> 'Result)
        : Table<'Result> =
        mkTable (leftJoinRows source.Rows inner outerKey innerKey resultSelector)

    [<CustomOperation("select")>]
    member _.Select(source: Table<'T>, [<ProjectionParameter>] selector: 'T -> 'U) : Table<'U> =
        mkTable (List.map selector source.Rows)

let table = TableBuilder()
