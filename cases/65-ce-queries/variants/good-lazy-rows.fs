module Solution

let private matching (key: 'other -> 'key) (others: 'other seq) =
    let groups = others |> List.ofSeq |> List.groupBy key |> dict

    fun key ->
        match groups.TryGetValue key with
        | true, found -> found
        | false, _ -> []

type TableBuilder() =
    member _.For(rows: seq<'row>, body: 'row -> seq<'next>) = Seq.collect body rows
    member _.Yield(row: 'row) = Seq.singleton row
    member _.Run(rows: seq<'row>) = List.ofSeq rows

    [<CustomOperation("where", MaintainsVariableSpace = true)>]
    member _.Where(rows, [<ProjectionParameter>] condition) = Seq.filter condition rows

    [<CustomOperation("sortBy", MaintainsVariableSpace = true)>]
    member _.SortBy(rows, [<ProjectionParameter>] key) = Seq.sortBy key rows

    [<CustomOperation("take", MaintainsVariableSpace = true)>]
    member _.Take(rows, count) = Seq.truncate count rows

    [<CustomOperation("join", IsLikeJoin = true)>]
    member _.Join(rows, others, rowKey, otherKey, combine) =
        let find = matching otherKey others
        rows |> Seq.collect (fun row -> find (rowKey row) |> Seq.map (combine row))

    [<CustomOperation("leftJoin", IsLikeJoin = true)>]
    member _.LeftJoin(rows, others, rowKey, otherKey, combine) =
        let find = matching otherKey others

        rows
        |> Seq.collect (fun row ->
            match find (rowKey row) with
            | [] -> [combine row None]
            | found -> found |> List.map (Some >> combine row))

    [<CustomOperation "select">]
    member _.Select(rows, [<ProjectionParameter>] value) = Seq.map value rows

let table = TableBuilder()
