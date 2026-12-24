module Solution

open System.Collections.Generic

/// The state of a table block: the rows collected so far.
type Table<'a> = Table of 'a list

/// Inner hash join: every row of the left side with every element of the right side
/// that has the same key. The right side is read once, the matches of a row keep the
/// order of the right side, rows without a match are dropped.
let private hashJoin (left: seq<'a>) (right: seq<'b>) (leftKey: 'a -> 'k)
                     (rightKey: 'b -> 'k) (combine: 'a -> 'b -> 'c) : seq<'c> =
    let groups = Dictionary<'k, ResizeArray<'b>>()
    for item in right do
        let key = rightKey item
        match groups.TryGetValue key with
        | true, bucket -> bucket.Add item
        | _ ->
            let bucket = ResizeArray()
            bucket.Add item
            groups.[key] <- bucket
    let acc = ResizeArray()
    for row in left do
        match groups.TryGetValue (leftKey row) with
        | true, bucket -> for item in bucket do acc.Add (combine row item)
        | _ -> ()
    List.ofSeq acc :> seq<'c>

/// Builds a query over lists, the way SQL does.
type TableBuilder() =

    member _.Yield(value: 'a) : Table<'a> = Table [ value ]

    member _.For(source: seq<'a>, body: 'a -> Table<'b>) : Table<'b> =
        let acc = ResizeArray()
        for item in source do
            match body item with Table rows -> for row in rows do acc.Add row
        Table (List.ofSeq acc)

    member _.Zero() : Table<'a> = Table []

    member _.Run(table: Table<'a>) : 'a list =
        match table with Table rows -> rows

    [<CustomOperation("where", MaintainsVariableSpace = true)>]
    member _.Where(table: Table<'a>, [<ProjectionParameter>] condition: 'a -> bool) : Table<'a> =
        match table with
        | Table rows -> Table (rows |> List.filter condition)

    // The two overloads cover the two positions a join can stand in: directly after
    // the for clause, where the compiler hands over the source itself, and later in
    // the block, where it hands over the rows collected so far.
    [<CustomOperation("join", IsLikeJoin = true, MaintainsVariableSpaceUsingBind = true)>]
    member _.Join(source: seq<'a>, right: seq<'b>, leftKey: 'a -> 'k, rightKey: 'b -> 'k,
                  combine: 'a -> 'b -> 'c) : seq<'c> =
        hashJoin source right leftKey rightKey combine

    [<CustomOperation("join", IsLikeJoin = true, MaintainsVariableSpaceUsingBind = true)>]
    member _.Join(table: Table<'a>, right: seq<'b>, leftKey: 'a -> 'k, rightKey: 'b -> 'k,
                  combine: 'a -> 'b -> 'c) : seq<'c> =
        match table with
        | Table rows -> hashJoin rows right leftKey rightKey combine

    [<CustomOperation("sortBy", MaintainsVariableSpace = true)>]
    member _.SortBy(table: Table<'a>, [<ProjectionParameter>] key: 'a -> 'k) : Table<'a> =
        match table with
        | Table rows ->
            rows
            |> List.mapi (fun index row -> (key row, index, row))
            |> List.sortBy (fun (key, index, _) -> key, index)
            |> List.map (fun (_, _, row) -> row)
            |> Table

    [<CustomOperation("take", MaintainsVariableSpace = true)>]
    member _.Take(table: Table<'a>, count: int) : Table<'a> =
        match table with
        | Table rows ->
            if count <= 0 then Table []
            else
                let rec go remaining acc rest =
                    if remaining = 0 || List.isEmpty rest then List.rev acc
                    else go (remaining - 1) (List.head rest :: acc) (List.tail rest)
                Table (go count [] rows)

    [<CustomOperation("groupBy")>]
    member _.GroupBy(table: Table<'a>, [<ProjectionParameter>] key: 'a -> 'k) : Table<'k * 'a list> =
        match table with
        | Table rows ->
            let order = ResizeArray<'k>()
            let groups = Dictionary<'k, ResizeArray<'a>>()
            for row in rows do
                let key = key row
                match groups.TryGetValue key with
                | true, bucket -> bucket.Add row
                | _ ->
                    order.Add key
                    let bucket = ResizeArray()
                    bucket.Add row
                    groups.[key] <- bucket
            Table (order |> Seq.map (fun key -> key, List.ofSeq groups.[key]) |> Seq.toList)

    [<CustomOperation("select")>]
    member _.Select(table: Table<'a>, [<ProjectionParameter>] value: 'a -> 'b) : Table<'b> =
        match table with
        | Table rows -> Table (List.map value rows)

let table = TableBuilder()
