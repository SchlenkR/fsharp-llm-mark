module Solution

open System.Collections.Generic

type Query<'a> = Query of 'a list

type TableBuilder() =
    member _.Yield(value: 'a) : Query<'a> = Query [ value ]

    member _.Return(value: 'a) : Query<'a> = Query [ value ]

    member _.Zero() : Query<unit> = Query []

    member _.Delay(body: unit -> Query<'a>) : Query<'a> = body ()

    member _.Run(Query rows : Query<'a>) : 'a list = rows

    member _.For(source: seq<'a>, body: 'a -> Query<'b>) : Query<'b> =
        Query [ for item in source do
                    match body item with
                    | Query rows -> yield! rows ]

    member _.For(state: Query<'a>, body: 'a -> Query<'b>) : Query<'b> =
        let (Query rows) = state
        Query [ for row in rows do
                    match body row with
                    | Query values -> yield! values ]

    member private _.JoinImpl(sourceRows: 'a list, other: seq<'b>, leftKey: 'a -> 'k, rightKey: 'b -> 'k, result: 'a -> 'b -> 'c) : Query<'c> =
        let isNullKey (key: 'k) = obj.ReferenceEquals(box key, null)
        let index = Dictionary<'k, ResizeArray<'b>>(HashIdentity.Structural)
        let mutable nullBucket: ResizeArray<'b> option = None

        for item in other do
            let k = rightKey item
            if isNullKey k then
                match nullBucket with
                | Some bucket -> bucket.Add item
                | None ->
                    let bucket = ResizeArray<'b>()
                    bucket.Add item
                    nullBucket <- Some bucket
            else
                match index.TryGetValue k with
                | true, bucket -> bucket.Add item
                | false, _ ->
                    let bucket = ResizeArray<'b>()
                    bucket.Add item
                    index.[k] <- bucket

        Query [ for row in sourceRows do
                    let k = leftKey row
                    if isNullKey k then
                        match nullBucket with
                        | Some bucket ->
                            for item in bucket do
                                yield result row item
                        | None -> ()
                    else
                        match index.TryGetValue k with
                        | true, bucket ->
                            for item in bucket do
                                yield result row item
                        | false, _ -> () ]

    [<CustomOperation("where", MaintainsVariableSpace = true)>]
    member _.Where(state: Query<'a>, [<ProjectionParameter>] predicate: 'a -> bool) : Query<'a> =
        let (Query rows) = state
        Query (List.filter predicate rows)

    [<CustomOperation("sortBy", MaintainsVariableSpace = true)>]
    member _.SortBy(state: Query<'a>, [<ProjectionParameter>] key: 'a -> 'k) : Query<'a> =
        let (Query rows) = state
        let sorted =
            rows
            |> List.mapi (fun i row -> key row, i, row)
            |> List.sortBy (fun (k, i, _) -> k, i)
            |> List.map (fun (_, _, row) -> row)
        Query sorted

    [<CustomOperation("take", MaintainsVariableSpace = true)>]
    member _.Take(state: Query<'a>, count: int) : Query<'a> =
        let (Query rows) = state
        let taken = if count <= 0 then [] else List.truncate count rows
        Query taken

    [<CustomOperation("join", IsLikeJoin = true, JoinConditionWord = "on")>]
    member this.Join(source: seq<'a>, other: seq<'b>, leftKey: 'a -> 'k, rightKey: 'b -> 'k, result: 'a -> 'b -> 'c) : Query<'c> =
        this.JoinImpl(List.ofSeq source, other, leftKey, rightKey, result)

    [<CustomOperation("join", IsLikeJoin = true, JoinConditionWord = "on")>]
    member this.Join(source: Query<'a>, other: seq<'b>, leftKey: 'a -> 'k, rightKey: 'b -> 'k, result: 'a -> 'b -> 'c) : Query<'c> =
        let (Query rows) = source
        this.JoinImpl(rows, other, leftKey, rightKey, result)

    [<CustomOperation("groupBy")>]
    member _.GroupBy(state: Query<'a>, [<ProjectionParameter>] key: 'a -> 'k) : Query<'k * 'a list> =
        let isNullKey (key: 'k) = obj.ReferenceEquals(box key, null)
        let (Query rows) = state
        let order = ResizeArray<'k * ResizeArray<'a>>()
        let groups = Dictionary<'k, ResizeArray<'a>>(HashIdentity.Structural)
        let mutable nullBucket: ResizeArray<'a> option = None

        for row in rows do
            let k = key row
            if isNullKey k then
                match nullBucket with
                | Some bucket -> bucket.Add row
                | None ->
                    let bucket = ResizeArray<'a>()
                    bucket.Add row
                    nullBucket <- Some bucket
                    order.Add((k, bucket))
            else
                match groups.TryGetValue k with
                | true, bucket -> bucket.Add row
                | false, _ ->
                    let bucket = ResizeArray<'a>()
                    bucket.Add row
                    groups.[k] <- bucket
                    order.Add((k, bucket))

        Query [ for k, bucket in order -> k, List.ofSeq bucket ]

    [<CustomOperation("select")>]
    member _.Select(state: Query<'a>, [<ProjectionParameter>] value: 'a -> 'b) : Query<'b> =
        let (Query rows) = state
        Query (List.map value rows)

let table = TableBuilder()
