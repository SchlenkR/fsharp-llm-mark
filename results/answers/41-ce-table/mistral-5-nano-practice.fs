module Solution

open System.Collections.Generic

type TableBuilder() =
    member _.Yield(value: 'a) : 'a list = [ value ]

    member _.For(source: seq<'a>, body: 'a -> 'b list) : 'b list =
        source |> Seq.collect body |> List.ofSeq

    member _.Run(rows) = rows

    [<CustomOperation("where", MaintainsVariableSpace = true)>]
    member _.Where(rows: 'a list, [<ProjectionParameter>] predicate: 'a -> bool) : 'a list =
        List.filter predicate rows

    [<CustomOperation("join", IsLikeJoin = true)>]
    member _.Join
        (rows: 'a list,
         other: seq<'b>,
         leftKey: 'a -> 'k,
         rightKey: 'b -> 'k,
         projector: 'a -> 'b -> 'c) : 'c list
        when 'k : equality =
        let hash (key: 'k) = LanguagePrimitives.GenericHash key
        let equal (left: 'k) (right: 'k) = LanguagePrimitives.GenericEquality left right
        let comparer = HashIdentity.FromFunctions(hash) equal
        let lookup = Dictionary<'k, ResizeArray<'b>>(comparer)
        let nullMatches = ResizeArray<'b>()

        use enumerator = other.GetEnumerator()
        while enumerator.MoveNext() do
            let item = enumerator.Current
            let key = rightKey item
            if isNull (box key) then
                nullMatches.Add(item)
            else
                match lookup.TryGetValue(key) with
                | true, matches -> matches.Add(item)
                | _ ->
                    let matches = ResizeArray<'b>()
                    matches.Add(item)
                    lookup.Add(key, matches)

        let result = ResizeArray<'c>()
        for row in rows do
            let key = leftKey row
            let matches =
                if isNull (box key) then
                    nullMatches
                else
                    match lookup.TryGetValue(key) with
                    | true, found -> found
                    | _ -> null
            if not (isNull matches) then
                for item in matches do
                    result.Add(projector row item)
        List.ofSeq result

    [<CustomOperation("sortBy", MaintainsVariableSpace = true)>]
    member _.SortBy(rows: 'a list, [<ProjectionParameter>] key: 'a -> 'k) : 'a list
        when 'k : comparison =
        rows
        |> List.mapi (fun index row -> key row, index, row)
        |> List.sortBy (fun (sortKey, index, _) -> sortKey, index)
        |> List.map (fun (_, _, row) -> row)

    [<CustomOperation("take", MaintainsVariableSpace = true)>]
    member _.Take(rows: 'a list, count: int) : 'a list =
        if count <= 0 then [] else List.truncate count rows

    [<CustomOperation("groupBy")>]
    member _.GroupBy(rows: 'a list, [<ProjectionParameter>] key: 'a -> 'k) : ('k * 'a list) list
        when 'k : equality =
        let hash (key: 'k) = LanguagePrimitives.GenericHash key
        let equal (left: 'k) (right: 'k) = LanguagePrimitives.GenericEquality left right
        let comparer = HashIdentity.FromFunctions(hash) equal
        let groups = Dictionary<'k, ResizeArray<'a>>(comparer)
        let nullGroup = ResizeArray<'a>()
        let mutable nullSeen = false
        let order = ResizeArray<'k>()

        for row in rows do
            let groupKey = key row
            if isNull (box groupKey) then
                if not nullSeen then
                    nullSeen <- true
                    order.Add(groupKey)
                nullGroup.Add(row)
            else
                match groups.TryGetValue(groupKey) with
                | true, group -> group.Add(row)
                | _ ->
                    let group = ResizeArray<'a>()
                    group.Add(row)
                    groups.Add(groupKey, group)
                    order.Add(groupKey)

        let result = ResizeArray<'k * 'a list>()
        for groupKey in order do
            let group =
                if isNull (box groupKey) then nullGroup
                else groups.[groupKey]
            result.Add(groupKey, List.ofSeq group)
        List.ofSeq result

    [<CustomOperation("select")>]
    member _.Select(rows: 'a list, [<ProjectionParameter>] projection: 'a -> 'b) : 'b list =
        List.map projection rows

let table = TableBuilder()
