module Solution

type TableBuilder() =
    member _.For<'T>(source: seq<'T>, body: 'T -> 'T) : 'T list =
        source |> Seq.map body |> List.ofSeq

    member _.Where<'T>(source: 'T list, predicate: 'T -> bool) : 'T list =
        source |> List.filter predicate

    member _.Join<'T, 'U, 'K>(source: 'T list, other: seq<'U>, leftKey: 'T -> 'K, rightKey: 'U -> 'K, body: 'T -> 'U -> 'T * 'U) : ('T * 'U) list =
        let others = List.ofSeq other
        let dict = System.Collections.Generic.Dictionary<'K, 'U list>()
        for u in others do
            let k = rightKey u
            match dict.TryGetValue(k) with
            | true, existing -> dict.[k] <- existing @ [u]
            | false, _ -> dict.[k] <- [u]
        source
        |> List.collect (fun t ->
            match dict.TryGetValue(leftKey t) with
            | true, us -> us |> List.map (fun u -> body t u)
            | false, _ -> [])

    member _.SortBy<'T, 'K when 'K : comparison>(source: 'T list, key: 'T -> 'K) : 'T list =
        source
        |> List.mapi (fun i t -> (key t, i, t))
        |> List.sortBy (fun (k, i, _) -> (k, i))
        |> List.map (fun (_, _, t) -> t)

    member _.Take<'T>(source: 'T list, count: int) : 'T list =
        if count <= 0 then [] else List.truncate count source

    member _.GroupBy<'T, 'K>(source: 'T list, key: 'T -> 'K) : ('K * 'T list) list =
        let indexByKey = System.Collections.Generic.Dictionary<'K, int>()
        let mutable groups: ('K * 'T list) list = []
        for t in source do
            let k = key t
            match indexByKey.TryGetValue(k) with
            | true, idx ->
                let (k2, rows) = groups.[idx]
                groups <- groups |> List.updateAt idx (k2, rows @ [t])
            | false, _ ->
                indexByKey.[k] <- groups.Length
                groups <- groups @ [(k, [t])]
        groups

    member _.Select<'T, 'U>(source: 'T list, value: 'T -> 'U) : 'U list =
        source |> List.map value

let table = TableBuilder()
