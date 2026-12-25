module Solution

type TableBuilder() =
    member _.Yield(value: 'a) : 'a list = [ value ]

    member _.For(source: seq<'a>, body: 'a -> 'b list) : 'b list =
        [ for item in source do
              yield! body item ]

    [<CustomOperation("where", MaintainsVariableSpace = true)>]
    member _.Where(rows: 'a list, [<ProjectionParameter>] condition: 'a -> bool) : 'a list =
        List.filter condition rows

    [<CustomOperation("sortBy", MaintainsVariableSpace = true)>]
    member _.SortBy(rows: 'a list, [<ProjectionParameter>] key: 'a -> 'k) : 'a list =
        List.sortBy key rows

    [<CustomOperation("take", MaintainsVariableSpace = true)>]
    member _.Take(rows: 'a list, count: int) : 'a list =
        List.truncate count rows

    [<CustomOperation("select")>]
    member _.Select(rows: 'a list, [<ProjectionParameter>] value: 'a -> 'b) : 'b list =
        List.map value rows

    [<CustomOperation("join", IsLikeJoin = true, JoinConditionWord = "on")>]
    member _.Join
        (source: seq<'row>,
         other: seq<'right>,
         key1: 'row -> 'key,
         key2: 'right -> 'key,
         result: 'row -> 'right -> 'result) : 'result list =
        let lookup = System.Collections.Generic.Dictionary<'key, ResizeArray<'right>>()
        for item in other do
            let k = key2 item
            match lookup.TryGetValue(k) with
            | true, list -> list.Add(item)
            | false, _ ->
                let list = ResizeArray<'right>()
                list.Add(item)
                lookup.[k] <- list
        [ for row in source do
              let k = key1 row
              match lookup.TryGetValue(k) with
              | true, list ->
                  for item in list do
                      yield result row item
              | false, _ -> () ]

    [<CustomOperation("leftJoin", IsLikeJoin = true, JoinConditionWord = "on")>]
    member _.LeftJoin
        (source: seq<'row>,
         other: seq<'right>,
         key1: 'row -> 'key,
         key2: 'right -> 'key,
         result: 'row -> 'right option -> 'result) : 'result list =
        let lookup = System.Collections.Generic.Dictionary<'key, ResizeArray<'right>>()
        for item in other do
            let k = key2 item
            match lookup.TryGetValue(k) with
            | true, list -> list.Add(item)
            | false, _ ->
                let list = ResizeArray<'right>()
                list.Add(item)
                lookup.[k] <- list
        [ for row in source do
              let k = key1 row
              match lookup.TryGetValue(k) with
              | true, list ->
                  for item in list do
                      yield result row (Some item)
              | false, _ ->
                  yield result row None ]

let table = TableBuilder()
