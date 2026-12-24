module Solution

open System.Collections.Generic

type TableBuilder() =
    member _.Yield(value: 'a) : 'a list = [value]

    member _.For(source: seq<'a>, body: 'a -> 'b list) : 'b list =
        source |> List.ofSeq |> List.collect body

    [<CustomOperation("where", MaintainsVariableSpace = true)>]
    member _.Where(rows: 'a list, [<ProjectionParameter>] condition: 'a -> bool) : 'a list =
        List.filter condition rows

    [<CustomOperation("sortBy", MaintainsVariableSpace = true)>]
    member _.SortBy(rows: 'a list, [<ProjectionParameter>] key: 'a -> 'k) : 'a list =
        List.sortBy key rows

    [<CustomOperation("take", MaintainsVariableSpace = true)>]
    member _.Take(rows: 'a list, count: int) : 'a list =
        List.truncate (max 0 count) rows

    [<CustomOperation("join", IsLikeJoin = true)>]
    member _.Join(
        left: 'a list,
        right: seq<'b>,
        leftKey: 'a -> 'k,
        rightKey: 'b -> 'k,
        combine: 'a -> 'b -> 'c) : 'c list =
        // Wrapping keys also permits null reference keys, which Dictionary itself rejects.
        let index = Dictionary<'k option, ResizeArray<'b>>()
        for item in right do
            let key = Some (rightKey item)
            match index.TryGetValue key with
            | true, matches -> matches.Add item
            | false, _ ->
                let matches = ResizeArray<'b>()
                matches.Add item
                index.Add(key, matches)

        let result = ResizeArray<'c>()
        for row in left do
            match index.TryGetValue(Some (leftKey row)) with
            | true, matches ->
                for item in matches do
                    result.Add(combine row item)
            | false, _ -> ()
        List.ofSeq result

    [<CustomOperation("groupBy")>]
    member _.GroupBy(rows: 'a list, [<ProjectionParameter>] key: 'a -> 'k) : ('k * 'a list) list =
        let index = Dictionary<'k option, ResizeArray<'a>>()
        let order = ResizeArray<'k>()
        for row in rows do
            let rowKey = key row
            let indexedKey = Some rowKey
            match index.TryGetValue indexedKey with
            | true, group -> group.Add row
            | false, _ ->
                let group = ResizeArray<'a>()
                group.Add row
                index.Add(indexedKey, group)
                order.Add rowKey
        [ for rowKey in order -> rowKey, List.ofSeq index[Some rowKey] ]

    [<CustomOperation("select")>]
    member _.Select(rows: 'a list, [<ProjectionParameter>] value: 'a -> 'b) : 'b list =
        List.map value rows

let table = TableBuilder()
