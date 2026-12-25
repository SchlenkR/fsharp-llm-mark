module Solution

open System
open System.Collections.Generic
open System.Threading

type TableSource<'T>(f: unit -> 'T list) =
    let rows = lazy (f ())
    member _.Rows = rows.Value

type private Capture() =
    member val Active = false with get, set
    member val Left = Unchecked.defaultof<obj> with get, set
    member val Right = Unchecked.defaultof<obj> with get, set
    member val Count = 0 with get, set

let private captureSlot =
    new ThreadLocal<Capture>(Func<Capture>(fun () -> Capture()))

let private withCapture (f: unit -> bool) =
    let previous = captureSlot.Value
    let capture = Capture()
    capture.Active <- true
    captureSlot.Value <- capture
    try
        let result = f ()
        let keys =
            match capture.Count with
            | 1 -> Some (capture.Left, capture.Right)
            | _ -> None
        result, keys
    finally
        captureSlot.Value <- previous

let private withoutCapture (f: unit -> bool) =
    let capture = captureSlot.Value
    let active = capture.Active
    capture.Active <- false
    try
        f ()
    finally
        capture.Active <- active

let private booleanEquals (x: bool) (y: bool) =
    match x, y with
    | true, true -> true
    | false, false -> true
    | _ -> false

type private ObjComparer() =
    interface IEqualityComparer<obj> with
        member _.Equals(x: obj, y: obj) =
            LanguagePrimitives.GenericEquality x y
        member _.GetHashCode(x: obj) =
            hash x

type private JoinPlan<'U> =
    { RightIndex: Dictionary<obj, ResizeArray<int>>
      RightProbe: 'U
      ProbeRightKey: obj }

let private naiveJoin<'T, 'U>
    (leftOuter: bool)
    (leftRows: 'T array)
    (rightRows: 'U array)
    (predicate: 'T -> 'U -> bool) : ('T * 'U option) list =
    let output = ResizeArray<'T * 'U option>()
    for left in leftRows do
        let mutable matched = false
        for right in rightRows do
            if withoutCapture (fun () -> predicate left right) then
                matched <- true
                output.Add((left, Some right))
        if leftOuter && not matched then
            output.Add((left, None))
    List.ofSeq output

let private buildPlan<'T, 'U>
    (rightRows: 'U array)
    (probeLeft: 'T)
    (predicate: 'T -> 'U -> bool) : JoinPlan<'U> option =
    let index = Dictionary<obj, ResizeArray<int>>(ObjComparer())
    let mutable valid = true
    let mutable expectedLeft = Unchecked.defaultof<obj>
    let mutable probeRightKey = Unchecked.defaultof<obj>
    let mutable i = 0
    while valid && i < rightRows.Length do
        let right = rightRows.[i]
        let result, keys = withCapture (fun () -> predicate probeLeft right)
        match keys with
        | Some (leftKey, rightKey) ->
            let keysEqual = LanguagePrimitives.GenericEquality leftKey rightKey
            if not (booleanEquals result keysEqual) then
                valid <- false
            else
                if i <= 0 then
                    expectedLeft <- leftKey
                    probeRightKey <- rightKey
                elif not (LanguagePrimitives.GenericEquality leftKey expectedLeft) then
                    valid <- false
                if valid then
                    let bucket =
                        match index.TryGetValue(rightKey) with
                        | true, value -> value
                        | _ ->
                            let value = ResizeArray<int>()
                            index.Add(rightKey, value)
                            value
                    bucket.Add(i)
        | None ->
            valid <- false
        i <- i + 1
    if valid then
        Some
            { RightIndex = index
              RightProbe = rightRows.[0]
              ProbeRightKey = probeRightKey }
    else
        None

let private executeWithPlan<'T, 'U>
    (leftOuter: bool)
    (leftRows: 'T array)
    (rightRows: 'U array)
    (predicate: 'T -> 'U -> bool)
    (plan: JoinPlan<'U>) : ('T * 'U option) list option =
    let output = ResizeArray<'T * 'U option>()
    let mutable failed = false
    let mutable i = 0
    while not failed && i < leftRows.Length do
        let left = leftRows.[i]
        let result, keys = withCapture (fun () -> predicate left plan.RightProbe)
        match keys with
        | Some (leftKey, rightKey) ->
            let keysEqual = LanguagePrimitives.GenericEquality leftKey rightKey
            if (LanguagePrimitives.GenericEquality rightKey plan.ProbeRightKey
                && booleanEquals result keysEqual) then
                match plan.RightIndex.TryGetValue(leftKey) with
                | true, bucket ->
                    let mutable matched = false
                    for index in bucket do
                        if not failed then
                            let right = rightRows.[index]
                            if withoutCapture (fun () -> predicate left right) then
                                matched <- true
                                output.Add((left, Some right))
                            else
                                failed <- true
                    if not failed && leftOuter && not matched then
                        output.Add((left, None))
                | false ->
                    if leftOuter then
                        output.Add((left, None))
            else
                failed <- true
        | None ->
            failed <- true
        i <- i + 1
    if failed then None else Some (List.ofSeq output)

let private executeJoin<'T, 'U>
    (leftOuter: bool)
    (leftRows: 'T list)
    (rightRows: seq<'U>)
    (predicate: 'T -> 'U -> bool) : ('T * 'U option) list =
    let leftArray = List.toArray leftRows
    if leftArray.Length <= 0 then
        []
    else
        let rightArray = Seq.toArray rightRows
        let naive () = naiveJoin leftOuter leftArray rightArray predicate
        if rightArray.Length <= 0 then
            if leftOuter then
                leftArray
                |> Array.map (fun left -> (left, (None: 'U option)))
                |> Array.toList
            else
                []
        else
            match buildPlan rightArray leftArray.[0] predicate with
            | Some plan ->
                match executeWithPlan leftOuter leftArray rightArray predicate plan with
                | Some rows -> rows
                | None -> naive ()
            | None ->
                naive ()

let private sortRows<'T, 'Key> (projection: 'T -> 'Key) (rows: 'T list) : 'T list =
    let items =
        rows
        |> List.mapi (fun index row -> (projection row, index, row))
        |> List.toArray
    Array.sortInPlaceWith
        (fun (key1, index1, _) (key2, index2, _) ->
            match compare key1 key2 with
            | 0 -> compare index1 index2
            | result -> result)
        items
    items
    |> Array.map (fun (_, _, row) -> row)
    |> List.ofArray

type TableBuilder() =
    member _.For (sequence: seq<'T>, f: 'T -> TableSource<'U>) : TableSource<'U> =
        TableSource(fun () ->
            let output = ResizeArray<'U>()
            for item in sequence do
                let rows = (f item).Rows
                for row in rows do
                    output.Add(row)
            List.ofSeq output)

    member _.Yield (x: 'T) : TableSource<'T> =
        TableSource(fun () -> [x])

    member _.YieldFrom (source: seq<'T>) : TableSource<'T> =
        TableSource(fun () -> List.ofSeq source)

    member _.Run (source: TableSource<'T>) : 'T list =
        source.Rows

    [<CustomOperation("where", MaintainsVariableSpace = true)>]
    member _.Where (source: TableSource<'T>, predicate: 'T -> bool) : TableSource<'T> =
        TableSource(fun () -> List.filter predicate source.Rows)

    [<CustomOperation("select", MaintainsVariableSpace = true)>]
    member _.Select (source: TableSource<'T>, projection: 'T -> 'U) : TableSource<'U> =
        TableSource(fun () -> List.map projection source.Rows)

    [<CustomOperation("sortBy", IsLikeZip = true)>]
    member _.SortBy (source: TableSource<'T>, projection: 'T -> 'Key) : TableSource<'T> =
        TableSource(fun () -> sortRows projection source.Rows)

    [<CustomOperation("take", MaintainsVariableSpace = true)>]
    member _.Take (source: TableSource<'T>, count: int) : TableSource<'T> =
        TableSource(fun () -> source.Rows |> Seq.truncate count |> List.ofSeq)

    [<CustomOperation("join", JoinSequence = true)>]
    member _.Join (source: TableSource<'T>, inner: seq<'U>, predicate: 'T -> 'U -> bool) : TableSource<'T * 'U> =
        TableSource(fun () ->
            executeJoin false source.Rows inner predicate
            |> List.choose (fun (left, right) ->
                match right with
                | Some right -> Some (left, right)
                | None -> None))

    [<CustomOperation("leftJoin", JoinSequence = true)>]
    member _.LeftJoin (source: TableSource<'T>, inner: seq<'U>, predicate: 'T -> 'U -> bool) : TableSource<'T * 'U option> =
        TableSource(fun () -> executeJoin true source.Rows inner predicate)

let tableCaptureEquality (x: 'T) (y: 'T) : bool =
    let result = LanguagePrimitives.GenericEquality x y
    let capture = captureSlot.Value
    if capture.Active then
        capture.Left <- box x
        capture.Right <- box y
        capture.Count <- capture.Count + 1
    result

let inline (=) (x: 'T) (y: 'T) : bool =
    tableCaptureEquality x y

let table = TableBuilder()
