module Solution

open System.Collections.Generic

/// Wraps a join/group key so that null keys and any key type work in a Dictionary.
type JKey<'K>(value: 'K) =
    override this.Equals(other: obj) =
        match other with
        | :? JKey<'K> as k -> (box this.Value) = (box k.Value)
        | _ -> false
    override this.GetHashCode() =
        let b = box this.Value
        if isNull b then 0 else b.GetHashCode()
    member _.Value = value

type TableBuilder() =

    member _.Yield(item: 'a) : 'a list = [ item ]

    member _.Zero() : 'a list = []

    member _.For(items: seq<'a>, body: 'a -> 'a list) : 'a list =
        Seq.toList (Seq.collect body items)

    [<CustomOperation("where", MaintainsVariableSpace = true)>]
    member _.Where(rows: 'Row list, [<ProjectionParameter>] predicate: 'Row -> bool) : 'Row list =
        List.filter predicate rows

    [<CustomOperation("join", IsLikeJoin = true, JoinConditionWord = "on")>]
    member _.Join(rows: 'Row list,
                  innerSource: seq<'Inner>,
                  [<ProjectionParameter>] outerKey: 'Row -> 'Key,
                  [<ProjectionParameter>] innerKey: 'Inner -> 'Key,
                  resultSelector: 'Row -> 'Inner -> 'NewRow) : 'NewRow list =
        // Read the inner source exactly once and build a hash index of it.
        let innerList = Seq.toArray innerSource
        let index = Dictionary<JKey<'Key>, int list>()
        for i = innerList.Length - 1 downto 0 do
            let k = JKey (innerKey innerList[i])
            match index.TryGetValue k with
            | true, existing -> index[k] <- i :: existing
            | false, _ -> index[k] <- [ i ]
        rows
        |> List.collect (fun row ->
            match index.TryGetValue (JKey (outerKey row)) with
            | true, positions -> [ for p in positions -> resultSelector row innerList[p] ]
            | false, _ -> [])

    [<CustomOperation("sortBy", MaintainsVariableSpace = true)>]
    member _.SortBy(rows: 'Row list, [<ProjectionParameter>] key: 'Row -> 'Key) : 'Row list when 'Key : comparison =
        List.sortBy key rows

    [<CustomOperation("take", MaintainsVariableSpace = true)>]
    member _.Take(rows: 'Row list, count: int) : 'Row list =
        List.truncate count rows

    [<CustomOperation("groupBy")>]
    member _.GroupBy(rows: 'Row list, [<ProjectionParameter>] key: 'Row -> 'Key) : ('Key * 'Row list) list =
        let index = Dictionary<JKey<'Key>, int>()
        let groups = ResizeArray<'Key * 'Row list>()
        for row in rows do
            let k = key row
            let jk = JKey k
            match index.TryGetValue jk with
            | true, position ->
                let (existingKey, existingRows) = groups[position]
                groups[position] <- (existingKey, row :: existingRows)
            | false, _ ->
                index[jk] <- groups.Count
                groups.Add(k, [ row ])
        [ for (k, rowsOfKey) in groups -> (k, List.rev rowsOfKey) ]

    [<CustomOperation("select")>]
    member _.Select(rows: 'Row list, [<ProjectionParameter>] selector: 'Row -> 'Value) : 'Value list =
        List.map selector rows

let table = TableBuilder()
