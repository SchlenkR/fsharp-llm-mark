module Solution

open System
open System.Collections.Generic

type TableBuilder() =
    member _.Yield(value: 'a) : 'a list = [ value ]

    member _.For(source: seq<'a>, body: 'a -> 'b list) : 'b list =
        [ for item in source do
              yield! body item ]

    [<CustomOperation("where", MaintainsVariableSpace = true)>]
    member _.Where(rows: 'a list, [<ProjectionParameter>] predicate: 'a -> bool) : 'a list =
        rows |> List.filter predicate

    [<CustomOperation("sortBy", MaintainsVariableSpace = true)>]
    member inline _.SortBy(rows: 'a list, [<ProjectionParameter>] key: 'a -> 'k) : 'a list when 'k: comparison =
        // stable sort via index decoration
        rows
        |> List.mapi (fun i row -> (key row, i, row))
        |> List.sortWith (fun (k1, i1, _) (k2, i2, _) ->
            let c = compare k1 k2
            if c <> 0 then c else compare i1 i2)
        |> List.map (fun (_, _, row) -> row)

    [<CustomOperation("take", MaintainsVariableSpace = true)>]
    member _.Take(rows: 'a list, count: int) : 'a list =
        if count <= 0 then [] else List.truncate count rows

    [<CustomOperation("join", IsLikeJoin = true)>]
    member _.Join(leftRows: 'a list, rightSource: seq<'b>, [<ProjectionParameter>] leftKey: 'a -> 'k, [<ProjectionParameter>] rightKey: 'b -> 'k, combine: 'a -> 'b -> 'c) : 'c list when 'k: equality =
        let lookup = Dictionary<'k, ResizeArray<'b>>()
        for item in rightSource do
            let k = rightKey item
            match lookup.TryGetValue(k) with
            | true, arr -> arr.Add(item)
            | false, _ ->
                let arr = ResizeArray<'b>()
                arr.Add(item)
                lookup.[k] <- arr
        let result = ResizeArray<'c>()
        for left in leftRows do
            match lookup.TryGetValue(leftKey left) with
            | true, arr ->
                for right in arr do
                    result.Add(combine left right)
            | false, _ -> ()
        List.ofSeq result

    [<CustomOperation("select")>]
    member _.Select(rows: 'a list, [<ProjectionParameter>] projection: 'a -> 'b) : 'b list =
        rows |> List.map projection

    [<CustomOperation("groupBy")>]
    member _.GroupBy(rows: 'a list, [<ProjectionParameter>] key: 'a -> 'k) : ('k * 'a list) list when 'k: equality =
        let order = ResizeArray<'k>()
        let dict = Dictionary<'k, ResizeArray<'a>>()
        for row in rows do
            let k = key row
            match dict.TryGetValue(k) with
            | true, arr -> arr.Add(row)
            | false, _ ->
                let arr = ResizeArray<'a>()
                arr.Add(row)
                dict.[k] <- arr
                order.Add(k)
        [ for k in order -> (k, List.ofSeq dict.[k]) ]

let table = TableBuilder()
