module Solution

open System.Collections.Generic

type TableQuery<'T>(source: 'T list) =
    member this.Source = source

type TableBuilder() =
    member this.Run<'T>(query: TableQuery<'T>) : 'T list =
        query.Source

    member this.For<'T, 'U>(source: seq<'T>, body: 'T -> TableQuery<'U>) : TableQuery<'U> =
        TableQuery<'U>(Seq.toList source |> List.collect (fun x -> (body x).Source))

    member this.Where<'T>(predicate: 'T -> bool, body: unit -> TableQuery<'T>) : TableQuery<'T> =
        let inner = body()
        TableQuery<'T>(inner.Source |> List.filter predicate)

    member this.Join<'T1, 'T2, 'K when 'K : equality>(source: seq<'T2>, leftKey: 'T1 -> 'K, rightKey: 'T2 -> 'K, body: unit -> TableQuery<'T1>) : TableQuery<'T1 * 'T2> =
        let inner = body()
        let rightList = Seq.toList source
        let dict = Dictionary<'K, ResizeArray<'T2>>()
        for right in rightList do
            let k = rightKey right
            match dict.TryGetValue(k) with
            | true, arr -> arr.Add(right)
            | false, _ ->
                let arr = ResizeArray<'T2>()
                arr.Add(right)
                dict.[k] <- arr
        let result =
            inner.Source
            |> List.collect (fun left ->
                match dict.TryGetValue(leftKey left) with
                | true, arr -> arr |> Seq.map (fun right -> (left, right)) |> List.ofSeq
                | false, _ -> [])
        TableQuery<'T1 * 'T2>(result)

    member this.LeftJoin<'T1, 'T2, 'K when 'K : equality>(source: seq<'T2>, leftKey: 'T1 -> 'K, rightKey: 'T2 -> 'K, body: unit -> TableQuery<'T1>) : TableQuery<'T1 * 'T2 option> =
        let inner = body()
        let rightList = Seq.toList source
        let dict = Dictionary<'K, ResizeArray<'T2>>()
        for right in rightList do
            let k = rightKey right
            match dict.TryGetValue(k) with
            | true, arr -> arr.Add(right)
            | false, _ ->
                let arr = ResizeArray<'T2>()
                arr.Add(right)
                dict.[k] <- arr
        let result =
            inner.Source
            |> List.collect (fun left ->
                match dict.TryGetValue(leftKey left) with
                | true, arr -> arr |> Seq.map (fun right -> (left, Some right)) |> List.ofSeq
                | false, _ -> [(left, None)])
        TableQuery<'T1 * 'T2 option>(result)

    member this.SortBy<'T, 'K when 'K : comparison>(key: 'T -> 'K, body: unit -> TableQuery<'T>) : TableQuery<'T> =
        let inner = body()
        let indexed = inner.Source |> List.mapi (fun i x -> (key x, i, x))
        let sorted = indexed |> List.sortBy (fun (k, i, _) -> (k, i))
        TableQuery<'T>(sorted |> List.map (fun (_, _, x) -> x))

    member this.Take<'T>(count: int, body: unit -> TableQuery<'T>) : TableQuery<'T> =
        let inner = body()
        if count <= 0 then
            TableQuery<'T>([])
        else
            TableQuery<'T>(inner.Source |> List.truncate count)

    member this.Select<'T, 'U>(selector: 'T -> 'U, body: unit -> TableQuery<'T>) : TableQuery<'U> =
        let inner = body()
        TableQuery<'U>(inner.Source |> List.map selector)

    member this.Yield<'T>(value: 'T) : TableQuery<'T> =
        TableQuery<'T>([ value ])

    member this.YieldFrom<'T>(source: seq<'T>) : TableQuery<'T> =
        TableQuery<'T>(Seq.toList source)

    member this.Skip<'T>(count: int, body: unit -> TableQuery<'T>) : TableQuery<'T> =
        let inner = body()
        if count <= 0 then
            inner
        elif count >= List.length inner.Source then
            TableQuery<'T>([])
        else
            TableQuery<'T>(List.skip count inner.Source)

    member this.SortByDescending<'T, 'K when 'K : comparison>(key: 'T -> 'K, body: unit -> TableQuery<'T>) : TableQuery<'T> =
        let inner = body()
        let indexed = inner.Source |> List.mapi (fun i x -> (key x, i, x))
        let sorted =
            indexed
            |> List.sortWith (fun (k1, i1, _) (k2, i2, _) ->
                let c = compare k2 k1
                if c <> 0 then c else compare i1 i2)
        TableQuery<'T>(sorted |> List.map (fun (_, _, x) -> x))

    member this.Distinct<'T when 'T : equality>(body: unit -> TableQuery<'T>) : TableQuery<'T> =
        let inner = body()
        TableQuery<'T>(inner.Source |> List.distinct)

    member this.DistinctBy<'T, 'K when 'K : equality>(key: 'T -> 'K, body: unit -> TableQuery<'T>) : TableQuery<'T> =
        let inner = body()
        TableQuery<'T>(inner.Source |> List.distinctBy key)

    member this.Zero<'T>() : TableQuery<'T> =
        TableQuery<'T>([])

    member this.Delay<'T>(f: unit -> TableQuery<'T>) : TableQuery<'T> =
        f()

    member this.Combine<'T>(first: TableQuery<'T>, second: unit -> TableQuery<'T>) : TableQuery<'T> =
        TableQuery<'T>(first.Source @ (second()).Source)

let table = TableBuilder()
