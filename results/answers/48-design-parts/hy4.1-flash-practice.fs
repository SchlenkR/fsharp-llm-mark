module Solution

open Given

type private Entry =
    | Bought of decimal
    | Assembled of (PartNumber * decimal) array

type private Frame(current: PartNumber, components: (PartNumber * decimal) array) =
    member _.Current = current
    member _.Components = components
    member val NextIndex = 0 with get, set
    member val Accumulated = 0m with get, set

type Catalog = private { Entries: Map<PartNumber, Entry> }

module Catalog =

    let empty : Catalog = { Entries = Map.empty }

    let private childrenOf (entries: Map<PartNumber, Entry>) (part: PartNumber) : (PartNumber * decimal) array =
        match Map.tryFind part entries with
        | Some (Assembled components) -> components
        | _ -> [||]

    let private aggregate (components: (PartNumber * int) list) : (PartNumber * decimal) array =
        let quantities = System.Collections.Generic.Dictionary<PartNumber, decimal>()
        let order = System.Collections.Generic.List<PartNumber>()
        for (part, quantity) in components do
            let q = decimal quantity
            match quantities.TryGetValue part with
            | true, existing -> quantities.[part] <- existing + q
            | false, _ ->
                quantities.[part] <- q
                order.Add part
        order
        |> Seq.map (fun part -> part, quantities.[part])
        |> Seq.toArray

    let private cycleFrom (start: PartNumber) (entries: Map<PartNumber, Entry>) : PartNumber list option =
        let state = System.Collections.Generic.Dictionary<PartNumber, int>()
        let frames = System.Collections.Generic.List<Frame>()
        let push part =
            state.[part] <- 1
            frames.Add(Frame(part, childrenOf entries part))
        push start
        let mutable cycle = None
        while frames.Count > 0 && Option.isNone cycle do
            let frame = frames.[frames.Count - 1]
            if frame.NextIndex >= frame.Components.Length then
                state.[frame.Current] <- 2
                frames.RemoveAt(frames.Count - 1)
            else
                let next, _ = frame.Components.[frame.NextIndex]
                frame.NextIndex <- frame.NextIndex + 1
                if next = start then
                    cycle <- Some (frames |> Seq.map (fun f -> f.Current) |> Seq.toList)
                else
                    match state.TryGetValue next with
                    | true, 1 -> ()
                    | true, 2 -> ()
                    | _ -> push next
        cycle

    let buy (price: decimal) (part: PartNumber) (catalog: Catalog) : Result<Catalog, CatalogError> =
        if price < 0m then
            Error NegativePrice
        else
            Ok { catalog with Entries = Map.add part (Bought price) catalog.Entries }

    let assemble (components: (PartNumber * int) list) (part: PartNumber) (catalog: Catalog) : Result<Catalog, CatalogError> =
        match components with
        | [] -> Error NoComponents
        | _ ->
            let rec firstBadQuantity list =
                match list with
                | [] -> None
                | (p, q) :: rest ->
                    if q < 1 then Some (InvalidQuantity p) else firstBadQuantity rest
            match firstBadQuantity components with
            | Some error -> Error error
            | None ->
                let rec firstUnknown list =
                    match list with
                    | [] -> None
                    | (p, _) :: rest ->
                        if p <> part && not (Map.containsKey p catalog.Entries) then
                            Some (UnknownPart p)
                        else
                            firstUnknown rest
                match firstUnknown components with
                | Some error -> Error error
                | None ->
                    let entry = Assembled (aggregate components)
                    let tentative = Map.add part entry catalog.Entries
                    match cycleFrom part tentative with
                    | Some cycle -> Error (Cycle cycle)
                    | None -> Ok { catalog with Entries = tentative }

    let cost (part: PartNumber) (catalog: Catalog) : decimal option =
        let memo = System.Collections.Generic.Dictionary<PartNumber, decimal>()
        let frames = System.Collections.Generic.List<Frame>()
        let mutable missing = false
        let push current =
            match Map.tryFind current catalog.Entries with
            | None -> missing <- true
            | Some (Bought price) -> memo.[current] <- price
            | Some (Assembled components) -> frames.Add(Frame(current, components))
        push part
        while frames.Count > 0 && not missing do
            let frame = frames.[frames.Count - 1]
            if frame.NextIndex >= frame.Components.Length then
                memo.[frame.Current] <- frame.Accumulated
                frames.RemoveAt(frames.Count - 1)
            else
                let child, quantity = frame.Components.[frame.NextIndex]
                match memo.TryGetValue child with
                | true, childCost ->
                    frame.Accumulated <- frame.Accumulated + quantity * childCost
                    frame.NextIndex <- frame.NextIndex + 1
                | false, _ -> push child
        if missing then None else Some memo.[part]
