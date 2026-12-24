module Solution

open System.Collections.Generic

type Op =
    | WhereOp of bool
    | SortByOp of obj
    | TakeOp of int
    | SelectOp of obj
    | GroupByOp of obj * (obj -> obj list -> obj)

type Plan =
    | Leaf of obj
    | Op of Op * Plan
    | Many of Plan list

type State<'Row, 'Elem> = { Plan: Plan }

type JoinCacheEntry = {
    Inner: obj
    mutable KeySelector: obj
    FirstElem: obj option
    FirstKey: obj option
    Dict: Dictionary<obj, ResizeArray<obj>>
}

let rec appendPlan (prefix: Plan) (cont: Plan) : Plan =
    match prefix with
    | Leaf _ -> cont
    | Op (op, p) -> Op (op, appendPlan p cont)
    | Many _ -> failwith "prefix should be linear"

let rec collectBranches (plan: Plan) : (obj * Op list) list =
    match plan with
    | Leaf row -> [ (row, []) ]
    | Op (op, p) ->
        collectBranches p |> List.map (fun (row, ops) -> (row, op :: ops))
    | Many ps -> ps |> List.collect collectBranches

let rec extractRow (plan: Plan) : obj =
    match plan with
    | Leaf row -> row
    | Op (_, p) -> extractRow p
    | Many _ -> failwith "expected linear plan"

type TableBuilder() =
    let mutable currentRow: obj = null
    let mutable joinCaches = ResizeArray<JoinCacheEntry>()

    member _.Zero<'Row, 'Elem>() : State<'Row, 'Elem> =
        { Plan = Leaf currentRow }

    member _.Delay<'Row, 'Elem>(f: unit -> State<'Row, 'Elem>) : State<'Row, 'Elem> =
        f()

    member _.For<'T, 'Row, 'Elem>(source: seq<'T>, body: 'T -> State<'Row, 'Elem>) : State<'Row, 'Elem> =
        let oldCaches = joinCaches
        joinCaches <- ResizeArray<JoinCacheEntry>()
        try
            let plans = ResizeArray<Plan>()
            for item in source do
                currentRow <- box item
                let st = body item
                plans.Add(st.Plan)
            { Plan = Many (List.ofSeq plans) }
        finally
            joinCaches <- oldCaches

    [<CustomOperation("where", MaintainsVariableSpace = true)>]
    member _.Where<'Row, 'Elem>(state: State<'Row, 'Elem>, condition: bool) : State<'Row, 'Elem> =
        { Plan = Op(WhereOp condition, state.Plan) }

    [<CustomOperation("sortBy", MaintainsVariableSpace = true)>]
    member _.SortBy<'Row, 'Elem, 'Key>(state: State<'Row, 'Elem>, key: 'Key) : State<'Row, 'Elem> =
        { Plan = Op(SortByOp (box key), state.Plan) }

    [<CustomOperation("take", MaintainsVariableSpace = true)>]
    member _.Take<'Row, 'Elem>(state: State<'Row, 'Elem>, count: int) : State<'Row, 'Elem> =
        { Plan = Op(TakeOp count, state.Plan) }

    [<CustomOperation("select")>]
    member _.Select<'Row, 'Elem, 'Value>(state: State<'Row, 'Elem>, value: 'Value) : State<'Row, 'Value> =
        { Plan = Op(SelectOp (box value), state.Plan) }

    [<CustomOperation("groupBy")>]
    member _.GroupBy<'Row, 'Elem, 'Key>(state: State<'Row, 'Elem>, key: 'Key) : State<'Row, 'Key * 'Row list> =
        let makeGroup (keyObj: obj) (rowObjs: obj list) : obj =
            let k = unbox<'Key> keyObj
            let rows = rowObjs |> List.map (fun r -> unbox<'Row> r)
            box (k, rows)
        { Plan = Op(GroupByOp (box key, makeGroup), state.Plan) }

    [<CustomOperation("join", IsLikeJoin = true, JoinConditionWord = "on", MaintainsVariableSpace = true)>]
    member _.Join<'Outer, 'Inner, 'Key, 'FinalRow, 'Elem when 'Key : equality>
        (state: State<'Outer, 'Elem>,
         inner: seq<'Inner>,
         outerKey: 'Key,
         innerKey: 'Inner -> 'Key,
         continuation: 'Inner -> State<'FinalRow, 'Elem>) : State<'FinalRow, 'Elem> =

        let outerVal = unbox<'Outer> (extractRow state.Plan)
        let innerObj = box inner
        let keySelectorObj = box innerKey

        let mutable found: JoinCacheEntry option = None

        for entry in joinCaches do
            if found.IsNone && obj.ReferenceEquals(entry.Inner, innerObj) then
                if obj.ReferenceEquals(entry.KeySelector, keySelectorObj) then
                    found <- Some entry
                else
                    match entry.FirstElem with
                    | None ->
                        entry.KeySelector <- keySelectorObj
                        found <- Some entry
                    | Some e ->
                        let newKey = box (innerKey (unbox<'Inner> e))
                        if obj.Equals(newKey, entry.FirstKey.Value) then
                            entry.KeySelector <- keySelectorObj
                            found <- Some entry

        let entry =
            match found with
            | Some e -> e
            | None ->
                let dict = Dictionary<obj, ResizeArray<obj>>()
                let mutable firstElem = None
                let mutable firstKey = None
                for item in inner do
                    let k = box (innerKey item)
                    if firstElem.IsNone then
                        firstElem <- Some (box item)
                        firstKey <- Some k
                    match dict.TryGetValue(k) with
                    | true, list -> list.Add(box item)
                    | false, _ ->
                        let list = ResizeArray<obj>()
                        list.Add(box item)
                        dict.[k] <- list
                let e = {
                    Inner = innerObj
                    KeySelector = keySelectorObj
                    FirstElem = firstElem
                    FirstKey = firstKey
                    Dict = dict
                }
                joinCaches.Add(e)
                e

        let matches =
            match entry.Dict.TryGetValue(box outerKey) with
            | true, list -> list |> Seq.toList
            | false, _ -> []

        let combined = ResizeArray<Plan>()

        for m in matches do
            let innerElem = unbox<'Inner> m
            currentRow <- box (outerVal, innerElem)
            let contState = continuation innerElem
            combined.Add(appendPlan state.Plan contState.Plan)

        { Plan = Many (List.ofSeq combined) }

    member _.Run<'Row, 'Elem>(state: State<'Row, 'Elem>) : 'Elem list =
        let branches =
            collectBranches state.Plan
            |> List.map (fun (row, ops) -> (row, List.rev ops))

        let rec process (bs: (obj * Op list) list) : 'Elem list =
            match bs with
            | [] -> []
            | (_, ops) :: _ ->
                match ops with
                | [] ->
                    bs |> List.map (fun (row, _) -> unbox<'Elem> row)

                | SelectOp _ :: _ ->
                    bs |> List.map (fun (_, ops) ->
                        match ops with
                        | SelectOp v :: _ -> unbox<'Elem> v
                        | _ -> failwith "inconsistent select")

                | GroupByOp _ :: _ ->
                    let makeGroup =
                        match bs with
                        | (_, GroupByOp (_, mg) :: _) :: _ -> mg
                        | _ -> failwith "inconsistent groupBy"

                    let groupKeys = ResizeArray<obj>()
                    let groupRows = ResizeArray<ResizeArray<obj>>()
                    let index = Dictionary<obj, int>()

                    for (row, ops) in bs do
                        match ops with
                        | GroupByOp (key, _) :: _ ->
                            let idx =
                                match index.TryGetValue(key) with
                                | true, i -> i
                                | false, _ ->
                                    let i = groupKeys.Count
                                    index.[key] <- i
                                    groupKeys.Add(key)
                                    groupRows.Add(ResizeArray())
                                    i
                            groupRows.[idx].Add(row)
                        | _ -> failwith "inconsistent groupBy"

                    [ for i in 0 .. groupKeys.Count - 1 do
                          let key = groupKeys.[i]
                          let rows = groupRows.[i] |> Seq.toList
                          let value = makeGroup key rows
                          yield unbox<'Elem> value ]

                | WhereOp _ :: _ ->
                    let filtered =
                        bs |> List.choose (fun (row, ops) ->
                            match ops with
                            | WhereOp b :: rest -> if b then Some(row, rest) else None
                            | _ -> failwith "inconsistent where")
                    process filtered

                | SortByOp _ :: _ ->
                    let withKeys =
                        bs |> List.mapi (fun i (row, ops) ->
                            match ops with
                            | SortByOp k :: rest -> (i, k, row, rest)
                            | _ -> failwith "inconsistent sortBy")

                    let sorted =
                        withKeys |> List.sortWith (fun (i1, k1, _, _) (i2, k2, _, _) ->
                            let c = Comparer<obj>.Default.Compare(k1, k2)
                            if c <> 0 then c else compare i1 i2)

                    let next = sorted |> List.map (fun (_, _, row, rest) -> (row, rest))
                    process next

                | TakeOp _ :: _ ->
                    match bs with
                    | [] -> []
                    | (_, ops) :: _ ->
                        match ops with
                        | TakeOp n :: _ ->
                            let taken = bs |> List.truncate n
                            let next =
                                taken |> List.map (fun (row, ops) ->
                                    match ops with
                                    | TakeOp _ :: rest -> (row, rest)
                                    | _ -> failwith "inconsistent take")
                            process next
                        | _ -> failwith "inconsistent take"

        process branches

let table = TableBuilder()
