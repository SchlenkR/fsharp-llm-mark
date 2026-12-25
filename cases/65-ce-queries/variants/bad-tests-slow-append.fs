module Solution

let private index key items =
    items
    |> Seq.fold (fun found item ->
        let earlier = found |> Map.tryFind (key item) |> Option.defaultValue []
        Map.add (key item) (earlier @ [item]) found) Map.empty

type TableBuilder() =
    member _.For(source: 'item seq, body: 'item -> 'row list) = source |> Seq.collect body |> List.ofSeq
    member _.Yield(row: 'row) = [row]

    [<CustomOperation("where", MaintainsVariableSpace = true)>]
    member _.Where(rows: 'row list, [<ProjectionParameter>] condition: 'row -> bool) = List.filter condition rows

    [<CustomOperation("join", IsLikeJoin = true)>]
    member _.Join(rows: 'row seq, others: 'other seq, rowKey: 'row -> 'key, otherKey: 'other -> 'key, combine: 'row -> 'other -> 'joined) =
        let matches = index otherKey others
        [for row in rows do for other in Map.tryFind (rowKey row) matches |> Option.defaultValue [] -> combine row other]

    [<CustomOperation("leftJoin", IsLikeJoin = true)>]
    member _.LeftJoin(rows: 'row seq, others: 'other seq, rowKey: 'row -> 'key, otherKey: 'other -> 'key, combine: 'row -> 'other option -> 'joined) =
        let matches = index otherKey others
        [for row in rows do
            match Map.tryFind (rowKey row) matches with
            | Some found -> for other in found do combine row (Some other)
            | None -> combine row None]

    [<CustomOperation("sortBy", MaintainsVariableSpace = true)>]
    member _.SortBy(rows: 'row list, [<ProjectionParameter>] key: 'row -> 'key) = List.sortBy key rows

    [<CustomOperation("take", MaintainsVariableSpace = true)>]
    member _.Take(rows: 'row list, count: int) = List.truncate count rows

    [<CustomOperation "select">]
    member _.Select(rows: 'row list, [<ProjectionParameter>] value: 'row -> 'value) = List.map value rows

let table = TableBuilder()
