module Solution

open System.Linq

type TableBuilder() =
    member _.For(source: 'item seq, body: 'item -> 'row list) = source |> Seq.map body |> List.concat
    member _.Yield(row: 'row) = [row]

    [<CustomOperation("where", MaintainsVariableSpace = true)>]
    member _.Where(rows: 'row list, [<ProjectionParameter>] condition: 'row -> bool) = List.filter condition rows

    [<CustomOperation("join", IsLikeJoin = true, JoinConditionWord = "on")>]
    member _.Join(rows: 'row seq, others: 'other seq, key: 'row -> 'key, otherKey: 'other -> 'key, combine: 'row -> 'other -> 'result) =
        let matches = others.ToLookup otherKey
        [for row in rows do for other in matches[key row] -> combine row other]

    [<CustomOperation("sortBy", MaintainsVariableSpace = true)>]
    member _.SortBy(rows: 'row list, [<ProjectionParameter>] key: 'row -> 'key) = List.sortBy key rows

    [<CustomOperation("take", MaintainsVariableSpace = true)>]
    member _.Take(rows: 'row list, count: int) = List.truncate count rows

    [<CustomOperation "groupBy">]
    member _.GroupBy(rows: 'row list, [<ProjectionParameter>] key: 'row -> 'key) = List.groupBy key rows

    [<CustomOperation "select">]
    member _.Select(rows: 'row list, [<ProjectionParameter>] value: 'row -> 'value) = List.map value rows

let table = TableBuilder()
