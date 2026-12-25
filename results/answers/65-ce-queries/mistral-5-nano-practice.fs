module Solution

open System.Collections.Generic
open Microsoft.FSharp.Core

type TableBuilder() =
    member _.Yield(value: 'a) : 'a list = [value]

    member _.For(source: seq<'a>, body: 'a -> 'b list) : 'b list =
        seq {
            for item in source do
                yield! body item
        }
        |> List.ofSeq

    member _.Delay(body: unit -> 'a) = body
    member _.Run(body: unit -> 'a) : 'a = body ()

    [<CustomOperation("where", MaintainsVariableSpace = true)>]
    member _.Where(rows: 'a list, [<ProjectionParameter>] predicate: 'a -> bool) : 'a list =
        List.filter predicate rows

    [<CustomOperation("sortBy", MaintainsVariableSpace = true)>]
    member _.SortBy(rows: 'a list, [<ProjectionParameter>] key: 'a -> 'k) : 'a list =
        List.sortBy key rows

    [<CustomOperation("take", MaintainsVariableSpace = true)>]
    member _.Take(rows: 'a list, count: int) : 'a list =
        if count <= 0 then [] else List.truncate count rows

    [<CustomOperation("join", IsLikeJoin = true)>]
    member _.Join(
        source: seq<'a>,
        other: seq<'b>,
        [<ProjectionParameter>] leftKey: 'a -> 'k,
        [<ProjectionParameter>] rightKey: 'b -> 'k,
        [<ProjectionParameter>] resultSelector: 'a -> 'b -> 'c) : 'c list =
        let lookup = Dictionary<'k, ResizeArray<'b>>()
        for item in other do
            let key = rightKey item
            match lookup.TryGetValue(key) with
            | true, items -> items.Add(item)
            | _ ->
                let items = ResizeArray<'b>()
                items.Add(item)
                lookup.Add(key, items)
        [
            for left in source do
                let key = leftKey left
                match lookup.TryGetValue(key) with
                | true, items ->
                    for right in items do
                        yield resultSelector left right
                | _ -> ()
        ]

    [<CustomOperation("leftJoin", IsLikeJoin = true)>]
    member _.LeftJoin(
        source: seq<'a>,
        other: seq<'b>,
        [<ProjectionParameter>] leftKey: 'a -> 'k,
        [<ProjectionParameter>] rightKey: 'b -> 'k,
        [<ProjectionParameter>] resultSelector: 'a -> 'b option -> 'c) : 'c list =
        let lookup = Dictionary<'k, ResizeArray<'b>>()
        for item in other do
            let key = rightKey item
            match lookup.TryGetValue(key) with
            | true, items -> items.Add(item)
            | _ ->
                let items = ResizeArray<'b>()
                items.Add(item)
                lookup.Add(key, items)
        [
            for left in source do
                let key = leftKey left
                match lookup.TryGetValue(key) with
                | true, items ->
                    for right in items do
                        yield resultSelector left (Some right)
                | _ ->
                    yield resultSelector left None
        ]

    [<CustomOperation("select")>]
    member _.Select(rows: 'a list, [<ProjectionParameter>] selector: 'a -> 'b) : 'b list =
        List.map selector rows

let table = TableBuilder()
