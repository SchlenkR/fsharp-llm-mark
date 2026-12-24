module Solution

open System.Collections.Generic

type Table<'T> internal (rows: seq<'T>) =
    member internal _.Rows = rows

type TableBuilder() =
    member _.Source(source: seq<'T>) : seq<'T> =
        source

    member _.For(source: seq<'T>, body: 'T -> Table<'U>) : Table<'U> =
        Table(seq {
            for item in source do
                yield! (body item).Rows
        })

    member _.Yield(value: 'T) : Table<'T> =
        Table(Seq.singleton value)

    member _.Zero() : Table<'T> =
        Table(Seq.empty)

    member _.Run(source: Table<'T>) : 'T list =
        List.ofSeq source.Rows

    [<CustomOperation("where", MaintainsVariableSpaceUsingBind = true)>]
    member _.Where(
        source: Table<'T>,
        [<ProjectionParameter>] condition: 'T -> bool
    ) : Table<'T> =
        Table(Seq.filter condition source.Rows)

    [<CustomOperation("join", IsLikeJoin = true, JoinConditionWord = "on", MaintainsVariableSpaceUsingBind = true)>]
    member _.Join<'Left, 'Right, 'Key, 'Result when 'Key : equality>(
        outer: Table<'Left>,
        inner: seq<'Right>,
        outerKey: 'Left -> 'Key,
        innerKey: 'Right -> 'Key,
        resultSelector: 'Left -> 'Right -> 'Result
    ) : Table<'Result> =
        let matches =
            Dictionary<'Key, ResizeArray<'Right>>(HashIdentity.Structural<'Key>)

        for item in inner do
            let key = innerKey item
            match matches.TryGetValue(key) with
            | true, items ->
                items.Add(item)
            | _ ->
                let items = ResizeArray<'Right>()
                items.Add(item)
                matches.Add(key, items)

        Table(seq {
            for left in outer.Rows do
                match matches.TryGetValue(outerKey left) with
                | true, items ->
                    for right in items do
                        yield resultSelector left right
                | _ ->
                    ()
        })

    [<CustomOperation("sortBy", MaintainsVariableSpaceUsingBind = true)>]
    member _.SortBy<'T, 'Key when 'Key : comparison>(
        source: Table<'T>,
        [<ProjectionParameter>] keySelector: 'T -> 'Key
    ) : Table<'T> =
        let sorted =
            source.Rows
            |> Seq.map (fun row -> keySelector row, row)
            |> List.ofSeq
            |> List.sortWith (fun (leftKey, _) (rightKey, _) ->
                compare leftKey rightKey)
            |> List.map snd

        Table(sorted :> seq<'T>)

    [<CustomOperation("take", MaintainsVariableSpaceUsingBind = true)>]
    member _.Take(source: Table<'T>, count: int) : Table<'T> =
        Table(Seq.truncate (max 0 count) source.Rows)

    [<CustomOperation("groupBy", MaintainsVariableSpaceUsingBind = true)>]
    member _.GroupBy<'T, 'Key when 'Key : equality>(
        source: Table<'T>,
        [<ProjectionParameter>] keySelector: 'T -> 'Key
    ) : Table<'Key * 'T list> =
        let groups =
            Dictionary<'Key, ResizeArray<'T>>(HashIdentity.Structural<'Key>)

        let order = ResizeArray<'Key>()

        for row in source.Rows do
            let key = keySelector row
            match groups.TryGetValue(key) with
            | true, rows ->
                rows.Add(row)
            | _ ->
                let rows = ResizeArray<'T>()
                rows.Add(row)
                groups.Add(key, rows)
                order.Add(key)

        let result =
            order
            |> Seq.map (fun key -> key, List.ofSeq groups[key])
            |> List.ofSeq

        Table(result :> seq<'Key * 'T list>)

    [<CustomOperation("select", MaintainsVariableSpaceUsingBind = true)>]
    member _.Select(
        source: Table<'T>,
        [<ProjectionParameter>] selector: 'T -> 'U
    ) : Table<'U> =
        Table(Seq.map selector source.Rows)

let table = TableBuilder()
