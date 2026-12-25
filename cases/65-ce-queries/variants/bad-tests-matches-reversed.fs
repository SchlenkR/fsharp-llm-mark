module Solution

open System.Collections.Generic

let private index (key: 'item -> 'key) (items: 'item seq) =
    let found = Dictionary<'key, 'item list>()

    for item in items do
        match found.TryGetValue(key item) with
        | true, earlier -> found[key item] <- item :: earlier
        | false, _ -> found[key item] <- [item]

    fun key ->
        match found.TryGetValue key with
        | true, items -> items
        | false, _ -> []

type TableBuilder() =
    member _.For(source: 'item seq, body: 'item -> 'row list) = source |> Seq.collect body |> List.ofSeq
    member _.Yield(row: 'row) = [row]

    [<CustomOperation("where", MaintainsVariableSpace = true)>]
    member _.Where(rows: 'row list, [<ProjectionParameter>] condition: 'row -> bool) = List.filter condition rows

    [<CustomOperation("join", IsLikeJoin = true)>]
    member _.Join(rows: 'row seq, others: 'other seq, rowKey: 'row -> 'key, otherKey: 'other -> 'key, combine: 'row -> 'other -> 'joined) =
        let matches = index otherKey others
        [for row in rows do for other in matches (rowKey row) -> combine row other]

    [<CustomOperation("leftJoin", IsLikeJoin = true)>]
    member _.LeftJoin(rows: 'row seq, others: 'other seq, rowKey: 'row -> 'key, otherKey: 'other -> 'key, combine: 'row -> 'other option -> 'joined) =
        let matches = index otherKey others
        [for row in rows do for other in (match matches (rowKey row) with [] -> [None] | found -> List.map Some found) -> combine row other]

    [<CustomOperation("sortBy", MaintainsVariableSpace = true)>]
    member _.SortBy(rows: 'row list, [<ProjectionParameter>] key: 'row -> 'key) = List.sortBy key rows

    [<CustomOperation("take", MaintainsVariableSpace = true)>]
    member _.Take(rows: 'row list, count: int) = List.truncate count rows

    [<CustomOperation "select">]
    member _.Select(rows: 'row list, [<ProjectionParameter>] value: 'row -> 'value) = List.map value rows

let table = TableBuilder()
