module Solution

open System.Collections.Generic

/// A computation builder for in-memory report queries.  The state of a block
/// is a sequence; Run turns the final state into the required F# list.
type TableBuilder() =
    member _.Yield(value: 'T) : seq<'T> =
        Seq.singleton value

    member _.Zero() : seq<'T> =
        Seq.empty

    member _.For(source: seq<'T>, body: 'T -> seq<'U>) : seq<'U> =
        Seq.collect body source

    member _.Run(source: seq<'T>) : 'T list =
        List.ofSeq source

    [<CustomOperation("where", MaintainsVariableSpace = true)>]
    member _.Where(source: seq<'T>, [<ProjectionParameter>] predicate: 'T -> bool) : seq<'T> =
        Seq.filter predicate source

    [<CustomOperation("sortBy", MaintainsVariableSpace = true)>]
    member _.SortBy(source: seq<'T>, [<ProjectionParameter>] key: 'T -> 'K) : seq<'T> =
        // The original position is part of the comparison, making the sort
        // stable independently of the stability of Array.sortWith.
        let decorated =
            source
            |> Seq.toArray
            |> Array.mapi (fun index item -> key item, index, item)

        let sorted =
            Array.sortWith
                (fun (leftKey, leftIndex, _) (rightKey, rightIndex, _) ->
                    let result = compare leftKey rightKey
                    if result <> 0 then result
                    else compare leftIndex rightIndex)
                decorated

        sorted
        |> Seq.map (fun (_, _, item) -> item)

    [<CustomOperation("take", MaintainsVariableSpace = true)>]
    member _.Take(source: seq<'T>, count: int) : seq<'T> =
        if count <= 0 then Seq.empty
        else Seq.truncate count source

    [<CustomOperation("select")>]
    member _.Select(source: seq<'T>, [<ProjectionParameter>] selector: 'T -> 'U) : seq<'U> =
        Seq.map selector source

    [<CustomOperation("join", IsLikeJoin = true)>]
    member _.Join
        (
            source: seq<'T>,
            other: seq<'U>,
            outerKey: 'T -> 'K,
            innerKey: 'U -> 'K,
            result: 'T -> 'U -> 'V
        ) : seq<'V> =
        seq {
            // Group the right input once.  ResizeArray preserves the order in
            // which equal-keyed right rows occurred.
            let groups = Dictionary<'K, ResizeArray<'U>>(HashIdentity.Structural<'K>)

            for item in other do
                let itemKey = innerKey item
                match groups.TryGetValue(itemKey) with
                | true, matches -> matches.Add(item)
                | false, _ ->
                    let matches = ResizeArray<'U>()
                    matches.Add(item)
                    groups.Add(itemKey, matches)

            for left in source do
                match groups.TryGetValue(outerKey left) with
                | true, matches ->
                    for right in matches do
                        yield result left right
                | false, _ -> ()
        }

    [<CustomOperation("leftJoin", IsLikeJoin = true)>]
    member _.LeftJoin
        (
            source: seq<'T>,
            other: seq<'U>,
            outerKey: 'T -> 'K,
            innerKey: 'U -> 'K,
            result: 'T -> 'U option -> 'V
        ) : seq<'V> =
        seq {
            let groups = Dictionary<'K, ResizeArray<'U>>(HashIdentity.Structural<'K>)

            for item in other do
                let itemKey = innerKey item
                match groups.TryGetValue(itemKey) with
                | true, matches -> matches.Add(item)
                | false, _ ->
                    let matches = ResizeArray<'U>()
                    matches.Add(item)
                    groups.Add(itemKey, matches)

            for left in source do
                match groups.TryGetValue(outerKey left) with
                | true, matches ->
                    for right in matches do
                        yield result left (Some right)
                | false, _ ->
                    yield result left None
        }

let table = TableBuilder()
