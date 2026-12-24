module Solution

open System.Collections.Generic

type TableBuilder() =
    member _.Delay (f: unit -> 'T) : 'T = f ()
    member _.Run (value: 'T) : 'T = value
    member _.Yield (value: 'T) : 'T list = [ value ]

    member _.For (source: seq<'T>, f: 'T -> 'U list) : 'U list =
        let output = ResizeArray<'U> ()
        for item in source do
            output.AddRange(f item)
        List.ofSeq output

    member _.Where (rows: 'T list, condition: 'T -> bool) : 'T list =
        List.filter condition rows

    member _.Select (rows: 'T list, projection: 'T -> 'U) : 'U list =
        List.map projection rows

    member _.SortBy (rows: 'T list, keySelector: 'T -> 'K) : 'T list =
        rows
        |> List.mapi (fun index row -> index, keySelector row, row)
        |> List.sortWith (fun (index1, key1, _) (index2, key2, _) ->
            let result = Comparer<'K>.Default.Compare(key1, key2)
            if result = 0 then compare index1 index2 else result)
        |> List.map (fun (_, _, row) -> row)

    member _.Take (rows: 'T list, count: int) : 'T list =
        if count <= 0 then
            []
        else
            let output = ResizeArray<'T> ()
            use enumerator = rows.GetEnumerator()
            let mutable remaining = count
            while remaining > 0 && enumerator.MoveNext() do
                output.Add enumerator.Current
                remaining <- remaining - 1
            List.ofSeq output

    member _.GroupBy
        (rows: 'T list, keySelector: 'T -> 'K) : ('K * 'T list) list
        when 'K : equality =
        let indices = Dictionary<'K, int>()
        let keys = ResizeArray<'K>()
        let groups = ResizeArray<ResizeArray<'T> >()
        for row in rows do
            let key = keySelector row
            match indices.TryGetValue(key) with
            | true, index -> groups.[index].Add row
            | false, _ ->
                let index = keys.Count
                let group = ResizeArray<'T>()
                group.Add row
                keys.Add key
                groups.Add group
                indices.Add(key, index)
        let output = ResizeArray<'K * 'T list>()
        for index = 0 to keys.Count - 1 do
            output.Add(keys.[index], List.ofSeq groups.[index])
        List.ofSeq output

    member _.Join
        (left: 'L list, right: seq<'R>, leftKey: 'L -> 'K, rightKey: 'R -> 'K)
        : ('L * 'R) list
        when 'K : equality =
        let buckets = Dictionary<'K, ResizeArray<'R> >()
        for item in right do
            let key = rightKey item
            match buckets.TryGetValue(key) with
            | true, bucket -> bucket.Add item
            | false, _ ->
                let bucket = ResizeArray<'R>()
                bucket.Add item
                buckets.Add(key, bucket)
        let output = ResizeArray<'L * 'R>()
        for item in left do
            let key = leftKey item
            match buckets.TryGetValue(key) with
            | true, bucket ->
                for matchingItem in bucket do
                    output.Add(item, matchingItem)
            | false, _ -> ()
        List.ofSeq output

    member this.Join
        (left: 'L list,
         right: seq<'R>,
         leftKey: 'L -> 'K,
         rightKey: 'R -> 'K,
         resultSelector: 'L -> 'R -> 'U) : 'U list
        when 'K : equality =
        this.Join(left, right, leftKey, rightKey)
        |> List.map (fun (leftItem, rightItem) -> resultSelector leftItem rightItem)

let table = TableBuilder()
