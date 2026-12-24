module Solution

open System
open System.Collections.Generic

/// Wraps a key so that null is a hashable value (Dictionary rejects null keys
/// outright, even with a custom comparer). Equality matches F# (=).
[<Struct; CustomEquality; NoComparison>]
type private KeyBox<'Key>(value: 'Key) =
    member _.Value = value

    interface IEquatable<KeyBox<'Key>> with
        member _.Equals(other: KeyBox<'Key>) =
            match box value, box other.Value with
            | null, null -> true
            | null, _ | _, null -> false
            | _ -> EqualityComparer<'Key>.Default.Equals(value, other.Value)

    override this.Equals(other: obj) =
        other :? KeyBox<'Key>
        && (this :> IEquatable<KeyBox<'Key>>).Equals(unbox<KeyBox<'Key>> other)

    override _.GetHashCode() =
        match box value with
        | null -> 0
        | _ -> EqualityComparer<'Key>.Default.GetHashCode(value)

/// A table of rows. Each row is also the variable space of names visible to
/// subsequent operations, so the compiler's generated For calls compose directly.
type Table<'Vars> = 'Vars list

type TableBuilder() =
    member _.Yield(value: 'Vars) : Table<'Vars> = [ value ]

    member _.For(source: seq<'Vars>, body: 'Vars -> Table<'Vars>) : Table<'Vars> =
        List.ofSeq source

    member _.Run(rows: Table<'Vars>) : Table<'Vars> = rows

    [<CustomOperation("where", MaintainsVariableSpace = true)>]
    member _.Where(source: Table<'Vars>, [<ProjectionParameter>] predicate: 'Vars -> bool) : Table<'Vars> =
        List.filter predicate source

    [<CustomOperation("sortBy", MaintainsVariableSpace = true)>]
    member _.SortBy(source: Table<'Vars>, [<ProjectionParameter>] key: 'Vars -> 'Key) : Table<'Vars> =
        List.sortBy key source

    [<CustomOperation("take", MaintainsVariableSpace = true)>]
    member _.Take(source: Table<'Vars>, count: int) : Table<'Vars> =
        if count <= 0 then [] else List.truncate count source

    [<CustomOperation("join", MaintainsVariableSpace = true, IsLikeJoin = true)>]
    member _.Join(source: Table<'Vars1>, other: seq<'Item>,
                  [<ProjectionParameter>] leftKey: 'Vars1 -> 'Key,
                  [<ProjectionParameter>] rightKey: 'Item -> 'Key,
                  combine: 'Vars1 -> 'Item -> 'Vars2) : Table<'Vars2> =
        if List.isEmpty source then
            []
        else
            let index = Dictionary<KeyBox<'Key>, ResizeArray<'Item>>()
            for item in other do
                let k = KeyBox(rightKey item)
                let mutable bucket = Unchecked.defaultof<ResizeArray<'Item>>
                if not (index.TryGetValue(k, &bucket)) then
                    bucket <- ResizeArray<'Item>()
                    index.Add(k, bucket)
                bucket.Add(item)
            let rows = ResizeArray<'Vars2>()
            for vars1 in source do
                let mutable bucket = Unchecked.defaultof<ResizeArray<'Item>>
                if index.TryGetValue(KeyBox(leftKey vars1), &bucket) then
                    for item in bucket do
                        rows.Add(combine vars1 item)
            List.ofSeq rows

    [<CustomOperation("select")>]
    member _.Select(source: Table<'Vars>, [<ProjectionParameter>] value: 'Vars -> 'Result) : 'Result list =
        List.map value source

    [<CustomOperation("groupBy")>]
    member _.GroupBy(source: Table<'Vars>, [<ProjectionParameter>] key: 'Vars -> 'Key) : ('Key * 'Vars list) list =
        let groups = Dictionary<KeyBox<'Key>, ResizeArray<'Vars>>()
        let order = ResizeArray<'Key>()
        for row in source do
            let k = key row
            let boxed = KeyBox k
            let mutable bucket = Unchecked.defaultof<ResizeArray<'Vars>>
            if not (groups.TryGetValue(boxed, &bucket)) then
                bucket <- ResizeArray<'Vars>()
                groups.Add(boxed, bucket)
                order.Add(k)
            bucket.Add(row)
        [ for k in order -> k, List.ofSeq groups[KeyBox k] ]

let table = TableBuilder()

// ---- temporary self-checks ----
let private check name expected found =
    if expected <> found then failwithf "%s: expected %A, got %A" name expected found

do
    let xs = [ 3; 1; 2; 1; 4; 1; 5 ]
    let r1 = table {
        for x in xs do
        where true
    }
    check "for only (where true)" xs r1

    let r2 = table {
        for x in xs do
        where (x % 2 = 1)
    }
    check "where" [ 3; 1; 1; 1; 5 ] r2

    let r3 = table {
        for x in xs do
        sortBy (x % 2)
    }
    check "sortBy stable" [ 2; 4; 3; 1; 1; 1; 5 ] r3

    let r4 = table {
        for x in xs do
        take 3
    }
    check "take" [ 3; 1; 2 ] r4

    let r5 = table {
        for x in xs do
        take 0
    }
    check "take 0" [] r5

    let r6 = table {
        for x in xs do
        take -5
    }
    check "take -5" [] r6

    let r7 = table {
        for x in xs do
        take 100
    }
    check "take big" xs r7

    let r8 = table {
        for x in xs do
        where (x % 2 = 1)
        sortBy x
        take 3
    }
    check "where sortBy take" [ 1; 1; 1 ] r8

    let r9 = table {
        for x in ([]: int list) do
        where (x > 0)
        sortBy x
        take 3
    }
    check "empty source" [] r9

    let r10 = table {
        for x in [| 1; 2; 3 |] do
        where true
    }
    check "array source" [ 1; 2; 3 ] r10

    let r11 = table {
        for x in (seq { 1 .. 3 }) do
        where true
    }
    check "seq source" [ 1; 2; 3 ] r11

    let r12 = table {
        for x in xs do
        groupBy x
    }
    check "groupBy" [ 3, [3]; 1, [1; 1; 1]; 2, [2]; 4, [4]; 5, [5] ] r12

    let r13 = table {
        for x in ([]: int list) do
        groupBy x
    }
    check "groupBy empty" [] r13

    let r14 = table {
        for x in xs do
        select (x * 2)
    }
    check "select" [ 6; 2; 4; 2; 8; 2; 10 ] r14

    let left = [ ("a", 1); ("b", 2); ("c", 3); ("a", 4) ]
    let right = [ ("a", 10); ("b", 20); ("a", 30); ("a", 40) ]
    let r15 = table {
        for l in left do
        join r in right on (fst l = fst r)
        where true
    }
    check "join"
        [ (("a", 1), ("a", 10)); (("a", 1), ("a", 30)); (("a", 1), ("a", 40));
          (("b", 2), ("b", 20));
          (("a", 4), ("a", 10)); (("a", 4), ("a", 30)); (("a", 4), ("a", 40)) ] r15

    let r16 = table {
        for l in ([]: (string * int) list) do
        join r in right on (fst l = fst r)
        where true
    }
    check "join empty left" [] r16

    let r17 = table {
        for l in left do
        join r in ([]: (string * int) list) on (fst l = fst r)
        where true
    }
    check "join empty right" [] r17

    let r18 = table {
        for l in left do
        join r in right on (fst l = fst r)
        groupBy (fst l)
    }
    check "join then groupBy"
        [ ("a", [ (("a", 1), ("a", 10)); (("a", 1), ("a", 30)); (("a", 1), ("a", 40));
                  (("a", 4), ("a", 10)); (("a", 4), ("a", 30)); (("a", 4), ("a", 40)) ]);
          ("b", [ (("b", 2), ("b", 20)) ]) ] r18

    let r19 = table {
        for l in left do
        join r in right on (fst l = fst r)
        select (snd l + snd r)
    }
    check "join then select" [ 11; 31; 41; 22; 14; 34; 44 ] r19

    let r20 = table {
        for l in left do
        join r in right on (fst l = fst r)
        where (snd r > 10)
        sortBy (snd r)
        take 4
        select (snd l + snd r)
    }
    check "join where sortBy take select" [ 22; 31; 34; 41 ] r20

    let t1 = [ (1, "x"); (2, "y") ]
    let t2 = [ ("x", 10); ("x", 11); ("y", 20) ]
    let t3 = [ (10, 'p'); (11, 'q'); (20, 'r') ]
    let r21 = table {
        for a in t1 do
        join b in t2 on (snd a = fst b)
        join c in t3 on (snd b = fst c)
        where true
    }
    check "two joins"
        [ ((1, "x"), ("x", 10), (10, 'p')); ((1, "x"), ("x", 11), (11, 'q')); ((2, "y"), ("y", 20), (20, 'r')) ] r21

    let tk1 = [ ((1, 2), "a"); ((3, 4), "b") ]
    let tk2 = [ ((1, 2), 100); ((1, 2), 200) ]
    let r22 = table {
        for a in tk1 do
        join b in tk2 on (fst a = fst b)
        where true
    }
    check "tuple join" [ (((1, 2), "a"), ((1, 2), 100)); (((1, 2), "a"), ((1, 2), 200)) ] r22

    let nk1 = [ (null: string), 1; "a", 2 ]
    let nk2 = [ (null: string), 10; "a", 20 ]
    let r23 = table {
        for a in nk1 do
        join b in nk2 on (fst a = fst b)
        where true
    }
    check "null join" [ ((null, 1), (null, 10)); (("a", 2), ("a", 20)) ] r23

    let r24 = table {
        for a in nk1 do
        groupBy (fst a)
    }
    check "null groupBy" [ (null, [ (null, 1) ]); ("a", [ "a", 2 ]) ] r24

    let mutable reads = 0
    let counted = seq { reads <- reads + 1; yield ("a", 1); yield ("b", 2) }
    let r25 = table {
        for x in [ ("a", 10); ("a", 20); ("b", 30) ] do
        join y in counted on (fst x = fst y)
        where true
    }
    check "read once" 1 reads
    check "read once rows" 3 r25.Length

    let mutable reads2 = 0
    let counted2 = seq { reads2 <- reads2 + 1; yield ("a", 1) }
    let r26 = table {
        for x in ([]: (string * int) list) do
        join y in counted2 on (fst x = fst y)
        where true
    }
    check "empty left read <= once" 0 reads2
    check "empty left rows" 0 r26.Length

    let sw = System.Diagnostics.Stopwatch.StartNew()
    let big1 = [ for i in 1 .. 20000 -> i % 1000, i ]
    let big2 = [ for i in 1 .. 20000 -> i % 1000, i ]
    let r27 = table {
        for a in big1 do
        join b in big2 on (fst a = fst b)
        select (snd a + snd b)
    }
    sw.Stop()
    check "big count" 400000 r27.Length
    if sw.Elapsed.TotalSeconds >= 1.0 then failwithf "too slow: %A" sw.Elapsed
    printfn "All self-checks passed; big join: %A" sw.Elapsed
