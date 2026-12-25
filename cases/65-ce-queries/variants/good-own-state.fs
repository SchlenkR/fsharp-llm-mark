module Solution

open System.Collections.Generic

type Table<'row> = private Table of 'row list

module private Table =
    let index (key: 'item -> 'key) (items: 'item seq) =
        let groups = Dictionary<'key, ResizeArray<'item>>()

        for item in items do
            match groups.TryGetValue(key item) with
            | true, group -> group.Add item
            | false, _ -> groups[key item] <- ResizeArray [item]

        groups

    let combineAll rowKey otherKey combineMatches others rows =
        let groups = index otherKey others

        rows
        |> List.collect (fun row ->
            match groups.TryGetValue(rowKey row) with
            | true, group -> combineMatches row (List.ofSeq group)
            | false, _ -> combineMatches row [])
        |> Table

    let join combine = fun row found -> List.map (combine row) found

    let leftJoin combine =
        fun row found ->
            match found with
            | [] -> [combine row None]
            | found -> found |> List.map (fun other -> combine row (Some other))

type TableBuilder() =
    member _.Source(items: seq<'item>) = Table(List.ofSeq items)
    member _.Source(table: Table<'row>) = table
    member _.For(Table rows, body: 'row -> Table<'next>) = Table(rows |> List.collect (fun row -> let (Table next) = body row in next))
    member _.Yield(row: 'row) = Table [row]
    member _.Run(Table rows: Table<'row>) = rows

    [<CustomOperation("where", MaintainsVariableSpace = true)>]
    member _.Where(Table rows, [<ProjectionParameter>] condition: 'row -> bool) = Table(List.filter condition rows)

    [<CustomOperation("sortBy", MaintainsVariableSpace = true)>]
    member _.SortBy(Table rows, [<ProjectionParameter>] key: 'row -> 'key) = Table(List.sortBy key rows)

    [<CustomOperation("take", MaintainsVariableSpace = true)>]
    member _.Take(Table rows: Table<'row>, count) = Table(List.truncate count rows)

    [<CustomOperation("join", IsLikeJoin = true)>]
    member _.Join(Table rows, Table others, rowKey: 'row -> 'key, otherKey: 'other -> 'key, combine: 'row -> 'other -> 'next) =
        Table.combineAll rowKey otherKey (Table.join combine) others rows

    [<CustomOperation("leftJoin", IsLikeJoin = true)>]
    member _.LeftJoin(Table rows, Table others, rowKey: 'row -> 'key, otherKey: 'other -> 'key, combine: 'row -> 'other option -> 'next) =
        Table.combineAll rowKey otherKey (Table.leftJoin combine) others rows

    [<CustomOperation "select">]
    member _.Select(Table rows, [<ProjectionParameter>] value: 'row -> 'value) = Table(List.map value rows)

let table = TableBuilder()
