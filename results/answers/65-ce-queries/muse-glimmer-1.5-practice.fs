module Solution

open System.Collections.Generic

type Rows<'a> = Rows of 'a list

type TableBuilder() =

    member _.Yield(value: 'a) : Rows<'a> = Rows [ value ]

    member _.Zero() : Rows<unit> = Rows []

    member _.Delay(body: unit -> Rows<'a>) : Rows<'a> = body ()

    member _.Run(rows: Rows<'a>) : 'a list =
        match rows with
        | Rows xs -> xs

    member _.Combine(first: Rows<unit>, rest: Rows<'a>) : Rows<'a> = rest

    member _.For(source: seq<'a>, body: 'a -> Rows<'b>) : Rows<'b> =
        let result = ResizeArray<'b>()
        for item in source do
            match body item with
            | Rows xs ->
                for x in xs do
                    result.Add(x)
        Rows (List.ofSeq result)

    member _.For(source: Rows<'a>, body: 'a -> Rows<'b>) : Rows<'b> =
        match source with
        | Rows xs ->
            let result = ResizeArray<'b>()
            for item in xs do
                match body item with
                | Rows ys ->
                    for y in ys do
                        result.Add(y)
            Rows (List.ofSeq result)

    member _.For(source: Rows<'a>, body: unit -> Rows<'b>) : Rows<'b> =
        body ()

    [<CustomOperation("where", MaintainsVariableSpace = true)>]
    member _.Where(rows: Rows<'a>, [<ProjectionParameter>] predicate: 'a -> bool) : Rows<'a> =
        match rows with
        | Rows xs -> Rows (List.filter predicate xs)

    [<CustomOperation("sortBy", MaintainsVariableSpace = true)>]
    member _.SortBy(rows: Rows<'a>, [<ProjectionParameter>] key: 'a -> 'k) : Rows<'a> when 'k : comparison =
        match rows with
        | Rows xs ->
            let indexed = List.indexed xs
            let sorted = List.sortBy (fun (i, x) -> (key x, i)) indexed
            Rows (List.map snd sorted)

    [<CustomOperation("take", MaintainsVariableSpace = true)>]
    member _.Take(rows: Rows<'a>, count: int) : Rows<'a> =
        match rows with
        | Rows xs ->
            if count <= 0 then
                Rows []
            else
                Rows (List.truncate count xs)

    [<CustomOperation("select", MaintainsVariableSpace = true)>]
    member _.Select(rows: Rows<'a>, [<ProjectionParameter>] f: 'a -> 'b) : Rows<'b> =
        match rows with
        | Rows xs -> Rows (List.map f xs)

    // Join with seq source (directly after for)
    [<CustomOperation("join", IsLikeJoin = true)>]
    member _.Join(source: seq<'a>, other: seq<'b>, leftKey: 'a -> 'k, rightKey: 'b -> 'k, result: 'a -> 'b -> 'c) : Rows<'c> when 'k : equality =
        let index = Dictionary<'k, ResizeArray<'b>>()
        for item in other do
            let k = rightKey item
            match index.TryGetValue(k) with
            | true, arr -> arr.Add(item)
            | false, _ ->
                let arr = ResizeArray<'b>()
                arr.Add(item)
                index.Add(k, arr)
        let resultList = ResizeArray<'c>()
        for left in source do
            let k = leftKey left
            match index.TryGetValue(k) with
            | true, matches ->
                for m in matches do
                    resultList.Add(result left m)
            | false, _ -> ()
        Rows (List.ofSeq resultList)

    // Join with Rows source (after other operations)
    [<CustomOperation("join", IsLikeJoin = true)>]
    member _.Join(source: Rows<'a>, other: seq<'b>, leftKey: 'a -> 'k, rightKey: 'b -> 'k, result: 'a -> 'b -> 'c) : Rows<'c> when 'k : equality =
        let index = Dictionary<'k, ResizeArray<'b>>()
        for item in other do
            let k = rightKey item
            match index.TryGetValue(k) with
            | true, arr -> arr.Add(item)
            | false, _ ->
                let arr = ResizeArray<'b>()
                arr.Add(item)
                index.Add(k, arr)
        let resultList = ResizeArray<'c>()
        match source with
        | Rows lefts ->
            for left in lefts do
                let k = leftKey left
                match index.TryGetValue(k) with
                | true, matches ->
                    for m in matches do
                        resultList.Add(result left m)
                | false, _ -> ()
        Rows (List.ofSeq resultList)

    // LeftJoin with seq source
    [<CustomOperation("leftJoin", IsLikeJoin = true)>]
    member _.LeftJoin(source: seq<'a>, other: seq<'b>, leftKey: 'a -> 'k, rightKey: 'b -> 'k, result: 'a -> 'b option -> 'c) : Rows<'c> when 'k : equality =
        let index = Dictionary<'k, ResizeArray<'b>>()
        for item in other do
            let k = rightKey item
            match index.TryGetValue(k) with
            | true, arr -> arr.Add(item)
            | false, _ ->
                let arr = ResizeArray<'b>()
                arr.Add(item)
                index.Add(k, arr)
        let resultList = ResizeArray<'c>()
        for left in source do
            let k = leftKey left
            match index.TryGetValue(k) with
            | true, matches ->
                for m in matches do
                    resultList.Add(result left (Some m))
            | false, _ -> resultList.Add(result left None)
        Rows (List.ofSeq resultList)

    // LeftJoin with Rows source
    [<CustomOperation("leftJoin", IsLikeJoin = true)>]
    member _.LeftJoin(source: Rows<'a>, other: seq<'b>, leftKey: 'a -> 'k, rightKey: 'b -> 'k, result: 'a -> 'b option -> 'c) : Rows<'c> when 'k : equality =
        let index = Dictionary<'k, ResizeArray<'b>>()
        for item in other do
            let k = rightKey item
            match index.TryGetValue(k) with
            | true, arr -> arr.Add(item)
            | false, _ ->
                let arr = ResizeArray<'b>()
                arr.Add(item)
                index.Add(k, arr)
        let resultList = ResizeArray<'c>()
        match source with
        | Rows lefts ->
            for left in lefts do
                let k = leftKey left
                match index.TryGetValue(k) with
                | true, matches ->
                    for m in matches do
                        resultList.Add(result left (Some m))
                | false, _ -> resultList.Add(result left None)
        Rows (List.ofSeq resultList)

let table = TableBuilder()
