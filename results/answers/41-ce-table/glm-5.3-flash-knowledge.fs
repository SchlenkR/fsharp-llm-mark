module Solution

open System
open System.Collections.Generic

type TableBuilder() =

    member _.Yield(x: 'T) : 'T list = [ x ]

    member _.For(source: seq<'T>, body: 'T -> 'U list) : 'U list =
        let res = ListCollector()
        use e = source.GetEnumerator()
        while e.MoveNext() do
            for y in body e.Current do
                res.Add y
        res.Close()

    member _.Bind(source: 'T list, body: 'T -> 'U list) : 'U list =
        let res = ListCollector()
        for x in source do
            for y in body x do
                res.Add y
        res.Close()

    member _.Run(rows: 'T list) : 'T list = rows

    [<CustomOperation("where")>]
    member _.Where(rows: 'T list, predicate: 'T -> bool) : 'T list =
        List.filter predicate rows

    [<CustomOperation("sortBy")>]
    member _.SortBy(rows: 'T list, keySelector: 'T -> 'K when 'K : comparison) : 'T list =
        List.sortWith (Comparer.CreateComparison (fun a b -> compare (keySelector a) (keySelector b))) rows

    [<CustomOperation("take")>]
    member _.Take(rows: 'T list, count: int) : 'T list =
        if count <= 0 then [] else Seq.truncate count rows |> List.ofSeq

    [<CustomOperation("select")>]
    member _.Select(rows: 'T list, projection: 'T -> 'U) : 'U list =
        List.map projection rows

    [<CustomOperation("groupBy", AllowIntoPattern = true)>]
    member _.GroupBy(rows: 'T list, keySelector: 'T -> 'K when 'K : comparison) : ('K * 'T list) list =
        let order = ListCollector()
        let groups = Dictionary<'K, 'T list>(HashIdentity.Structural)
        for row in rows do
            let k = keySelector row
            match groups.TryGetValue k with
            | true, existing -> groups[k] <- row :: existing
            | false, _ ->
                order.Add k
                groups[k] <- [ row ]
        let res = ListCollector()
        for k in order.Close() do
            let mutable items = groups[k]
            items <- List.ofSeq (Seq.rev items)
            res.Add (k, items)
        res.Close()

    [<CustomOperation("join", MaintainsVariableSpaceUsingBind = true, JoinConditionWord = "on")>]
    member _.Join(rows: 'Outer list,
                  outerKeySelector: 'Outer -> 'Key when 'Key : comparison,
                  innerSource: seq<'Inner>,
                  innerKeySelector: 'Inner -> 'Key,
                  resultSelector: 'Outer -> 'Inner -> 'Result) : 'Result list =
        let index = Dictionary<'Key, 'Inner list>(HashIdentity.Structural)
        let order = ListCollector()
        for item in innerSource do
            let k = innerKeySelector item
            match index.TryGetValue k with
            | true, existing -> index[k] <- item :: existing
            | false, _ ->
                order.Add k
                index[k] <- [ item ]
        let res = ListCollector()
        for outer in rows do
            match index.TryGetValue (outerKeySelector outer) with
            | true, matches ->
                for inner in List.ofSeq (Seq.rev matches) do
                    res.Add (resultSelector outer inner)
            | false, _ -> ()
        res.Close()

let table = TableBuilder()
