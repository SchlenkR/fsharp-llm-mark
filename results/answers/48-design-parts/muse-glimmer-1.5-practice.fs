module Solution

open Given
open System.Collections.Generic

type private Entry =
    | Bought of decimal
    | Assembled of (PartNumber * int) list

type Catalog = private { Entries: Map<PartNumber, Entry> }

module Catalog =
    let empty : Catalog = { Entries = Map.empty }

    let buy (price: decimal) (part: PartNumber) (catalog: Catalog) : Result<Catalog, CatalogError> =
        if price < 0m then Error NegativePrice
        else Ok { Entries = Map.add part (Bought price) catalog.Entries }

    let assemble (components: (PartNumber * int) list) (part: PartNumber) (catalog: Catalog) : Result<Catalog, CatalogError> =
        if List.isEmpty components then Error NoComponents
        else
            match components |> List.tryFind (fun (_, q) -> q < 1) with
            | Some (p, _) -> Error (InvalidQuantity p)
            | None ->
                match components |> List.tryFind (fun (p, _) -> not (Map.containsKey p catalog.Entries)) with
                | Some (p, _) -> Error (UnknownPart p)
                | None ->
                    // aggregate duplicates preserving first occurrence order
                    let aggregated =
                        components
                        |> List.fold (fun (acc: Map<PartNumber, int>) (p, q) ->
                            Map.add p (defaultArg (Map.tryFind p acc) 0 + q) acc) Map.empty
                        |> Map.toList
                    // cycle detection: can any component reach `part`?
                    let doneSet = HashSet<PartNumber>()
                    let rec dfs (node: PartNumber) : PartNumber list option =
                        if node = part then Some [part]
                        elif doneSet.Contains node then None
                        else
                            match Map.tryFind node catalog.Entries with
                            | Some (Assembled children) ->
                                let mutable result: PartNumber list option = None
                                let mutable i = 0
                                while result.IsNone && i < children.Length do
                                    let child = fst children.[i]
                                    match dfs child with
                                    | Some path -> result <- Some (node :: path)
                                    | None -> ()
                                    i <- i + 1
                                if result.IsNone then doneSet.Add node |> ignore
                                result
                            | _ -> doneSet.Add node |> ignore; None
                    let cycle =
                        aggregated
                        |> List.tryPick (fun (p, _) -> dfs p)
                    match cycle with
                    | Some path ->
                        // path is from first component to part; cycle = [part] + path without last (part)
                        let cycleList = part :: (path |> List.take (List.length path - 1))
                        Error (Cycle cycleList)
                    | None ->
                        Ok { Entries = Map.add part (Assembled aggregated) catalog.Entries }

    let cost (part: PartNumber) (catalog: Catalog) : decimal option =
        if not (Map.containsKey part catalog.Entries) then None
        else
            let memo = Dictionary<PartNumber, decimal>()
            let rec compute (p: PartNumber) : decimal =
                match memo.TryGetValue p with
                | (true, v) -> v
                | _ ->
                    let v =
                        match Map.find p catalog.Entries with
                        | Bought price -> price
                        | Assembled children ->
                            children |> List.sumBy (fun (c, q) -> decimal q * compute c)
                    memo.[p] <- v
                    v
            Some (compute part)
