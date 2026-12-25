module Solution

open System.Collections.Generic

type TableBuilder() =

    member _.Source(source: seq<'T>) : list<'T> =
        Seq.toList source

    member _.For(source: seq<'T>, body: 'T -> list<'U>) : list<'U> =
        let results = ResizeArray<'U>()
        for item in source do
            for value in body item do
                results.Add(value)
        List.ofSeq results

    member _.Yield(value: 'T) : list<'T> =
        [ value ]

    member _.Zero() : list<'T> =
        []

    member _.Run(rows: list<'T>) : list<'T> =
        rows

    [<CustomOperation("where", MaintainsVariableSpace = true)>]
    member _.Where(
        rows: list<'Row>,
        [<ProjectionParameter>] predicate: 'Row -> bool) : list<'Row> =
        List.filter predicate rows

    [<CustomOperation("sortBy", MaintainsVariableSpace = true)>]
    member _.SortBy(
        rows: list<'Row>,
        [<ProjectionParameter>] keySelector: 'Row -> 'Key) : list<'Row> =
        rows
        |> List.mapi (fun index row -> (keySelector row, index, row))
        |> List.sortWith (fun (key1, index1, _) (key2, index2, _) ->
            let c = compare key1 key2
            if c <> 0 then c else compare index1 index2)
        |> List.map (fun (_, _, row) -> row)

    [<CustomOperation("take", MaintainsVariableSpace = true)>]
    member _.Take(rows: list<'Row>, count: int) : list<'Row> =
        if count <= 0 then [] else List.truncate count rows

    [<CustomOperation("select", MaintainsVariableSpace = true)>]
    member _.Select(
        rows: list<'Row>,
        [<ProjectionParameter>] selector: 'Row -> 'Result) : list<'Result> =
        List.map selector rows

    [<CustomOperation("join", IsLikeJoin = true, JoinConditionWord = "on")>]
    member _.Join(
        rows: list<'Outer>,
        other: seq<'Inner>,
        outerKey: 'Outer -> 'Key,
        innerKey: 'Inner -> 'Key,
        resultSelector: 'Outer -> 'Inner -> 'Result) : list<'Result> =

        let index = Dictionary<'Key, ResizeArray<'Inner>>()

        for inner in other do
            let key = innerKey inner
            match index.TryGetValue(key) with
            | true, matches ->
                matches.Add(inner)
            | false, _ ->
                let matches = ResizeArray<'Inner>()
                matches.Add(inner)
                index.Add(key, matches)

        let results = ResizeArray<'Result>()

        for outer in rows do
            match index.TryGetValue(outerKey outer) with
            | true, matches ->
                for inner in matches do
                    results.Add(resultSelector outer inner)
            | false, _ -> ()

        List.ofSeq results

    [<CustomOperation("leftJoin", IsLikeJoin = true, JoinConditionWord = "on")>]
    member _.LeftJoin(
        rows: list<'Outer>,
        other: seq<'Inner>,
        outerKey: 'Outer -> 'Key,
        innerKey: 'Inner -> 'Key,
        resultSelector: 'Outer -> 'Inner option -> 'Result) : list<'Result> =

        let index = Dictionary<'Key, ResizeArray<'Inner>>()

        for inner in other do
            let key = innerKey inner
            match index.TryGetValue(key) with
            | true, matches ->
                matches.Add(inner)
            | false, _ ->
                let matches = ResizeArray<'Inner>()
                matches.Add(inner)
                index.Add(key, matches)

        let results = ResizeArray<'Result>()

        for outer in rows do
            match index.TryGetValue(outerKey outer) with
            | true, matches ->
                for inner in matches do
                    results.Add(resultSelector outer (Some inner))
            | false, _ ->
                results.Add(resultSelector outer None)

        List.ofSeq results

let table = TableBuilder()
