module Solution

open System.Linq

type Table<'T>(rows: seq<'T>) =
    member internal _.Rows : seq<'T> = rows
    interface System.Collections.Generic.IEnumerable<'T> with
        member _.GetEnumerator() = rows.GetEnumerator()
    interface System.Collections.IEnumerable with
        member _.GetEnumerator() = rows.GetEnumerator() :> System.Collections.IEnumerator

type TableBuilder() =
    member _.Zero<'T>() : Table<'T> =
        Table(Seq.empty)

    member _.Yield(value: 'T) : Table<'T> =
        Table(Seq.singleton value)

    member _.Return(value: 'T) : Table<'T> =
        Table(Seq.singleton value)

    member _.Bind(source: Table<'T>, f: 'T -> Table<'U>) : Table<'U> =
        Table(seq {
            for row in source.Rows do
                yield! (f row).Rows
        })

    member _.For(source: seq<'T>, f: 'T -> Table<'U>) : Table<'U> =
        Table(seq {
            for item in source do
                yield! (f item).Rows
        })

    [<CustomOperation("where", MaintainsVariableSpaceUsingBind = true)>]
    member _.Where(source: Table<'T>, [<ProjectionParameter>] predicate: 'T -> bool) : Table<'T> =
        Table(Seq.filter predicate source.Rows)

    [<CustomOperation("join", MaintainsVariableSpaceUsingBind = true, IsLikeZip = true)>]
    member _.Join(source: Table<'T>, inner: seq<'U>, [<ProjectionParameter>] outerKey: 'T -> 'Key, [<ProjectionParameter>] innerKey: 'U -> 'Key) : Table<'T * 'U> =
        let joined =
            Enumerable.Join(
                source.Rows,
                inner,
                System.Func<'T, 'Key>(fun row -> outerKey row),
                System.Func<'U, 'Key>(fun row -> innerKey row),
                System.Func<'T, 'U, ('T * 'U)>(fun left right -> (left, right)))
        Table(joined)

    [<CustomOperation("sortBy", MaintainsVariableSpaceUsingBind = true)>]
    member _.SortBy(source: Table<'T>, [<ProjectionParameter>] keySelector: 'T -> 'Key) : Table<'T> =
        Table(Enumerable.OrderBy(source.Rows, System.Func<'T, 'Key>(fun row -> keySelector row)))

    [<CustomOperation("take", MaintainsVariableSpaceUsingBind = true)>]
    member _.Take(source: Table<'T>, count: int) : Table<'T> =
        Table(Enumerable.Take(source.Rows, count))

    [<CustomOperation("groupBy", MaintainsVariableSpace = false)>]
    member _.GroupBy(source: Table<'T>, [<ProjectionParameter>] keySelector: 'T -> 'Key) : Table<'Key * 'T list> =
        let grouped =
            Enumerable.GroupBy(source.Rows, System.Func<'T, 'Key>(fun row -> keySelector row))
            |> Seq.map (fun group -> (group.Key, Seq.toList group))
        Table(grouped)

    [<CustomOperation("select", MaintainsVariableSpace = false)>]
    member _.Select(source: Table<'T>, [<ProjectionParameter>] selector: 'T -> 'U) : Table<'U> =
        Table(Seq.map selector source.Rows)

    member _.Run(source: Table<'T>) : 'T list =
        Seq.toList source.Rows

let table = TableBuilder()
