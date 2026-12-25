module Solution

open System
open System.Collections.Generic

// A stable sort: rows with equal keys keep their original order.
let stableSortBy (keyFn: 'T -> 'Key) (source: seq<'T>) : seq<'T> when 'Key : comparison =
    source
    |> Seq.indexed
    |> Seq.sortBy (fun (i, x) -> (keyFn x, i))
    |> Seq.map snd

// Build a hash index from key to the list of elements with that key, in source order.
let buildIndex (extractKey: 'U -> 'Key) (source: seq<'U>) : Dictionary<'Key, ResizeArray<'U>> =
    let dict = Dictionary<'Key, ResizeArray<'U>>()
    for elem in source do
        let key = extractKey elem
        let mutable list = Unchecked.defaultof<ResizeArray<'U>>
        if not (dict.TryGetValue(key, &list)) then
            list <- ResizeArray()
            dict.[key] <- list
        list.Add elem
    dict

type TableBuilder() =
    member _.Yield(value: 'T) : seq<'T> =
        Seq.singleton value

    member _.Zero() : seq<'T> =
        Seq.empty

    member _.Delay(body: unit -> seq<'T>) : seq<'T> =
        body ()

    member _.Run(source: seq<'T>) : 'T list =
        List.ofSeq source

    member _.For(source: seq<'T>, body: 'T -> seq<'U>) : seq<'U> =
        Seq.collect body source

    [<CustomOperation("where", MaintainsVariableSpace = true)>]
    member _.Where(source: seq<'T>, [<ProjectionParameter>] predicate: 'T -> bool) : seq<'T> =
        Seq.filter predicate source

    [<CustomOperation("sortBy", MaintainsVariableSpace = true)>]
    member _.SortBy(source: seq<'T>, [<ProjectionParameter>] projection: 'T -> 'Key) : seq<'T> when 'Key : comparison =
        stableSortBy projection source

    [<CustomOperation("take", MaintainsVariableSpace = true)>]
    member _.Take(source: seq<'T>, count: int) : seq<'T> =
        Seq.truncate count source

    [<CustomOperation("select")>]
    member _.Select(source: seq<'T>, [<ProjectionParameter>] projection: 'T -> 'U) : seq<'U> =
        Seq.map projection source

    [<CustomOperation("join", MaintainsVariableSpace = true, IsLikeJoin = true)>]
    member _.Join(source: seq<'T>, other: seq<'U>, extractKey: 'T -> 'Key, extractOtherKey: 'U -> 'Key, resultSelector: 'T -> 'U -> 'V) : seq<'V> =
        let dict = buildIndex extractOtherKey other
        seq {
            for row in source do
                let key = extractKey row
                let mutable list = Unchecked.defaultof<ResizeArray<'U>>
                if dict.TryGetValue(key, &list) then
                    for rightElem in list do
                        yield resultSelector row rightElem
        }

    [<CustomOperation("leftJoin", MaintainsVariableSpace = true, IsLikeJoin = true)>]
    member _.LeftJoin(source: seq<'T>, other: seq<'U>, extractKey: 'T -> 'Key, extractOtherKey: 'U -> 'Key, resultSelector: 'T -> 'U option -> 'V) : seq<'V> =
        let dict = buildIndex extractOtherKey other
        seq {
            for row in source do
                let key = extractKey row
                let mutable list = Unchecked.defaultof<ResizeArray<'U>>
                if dict.TryGetValue(key, &list) then
                    for rightElem in list do
                        yield resultSelector row (Some rightElem)
                else
                    yield resultSelector row None
        }

let table = TableBuilder()
