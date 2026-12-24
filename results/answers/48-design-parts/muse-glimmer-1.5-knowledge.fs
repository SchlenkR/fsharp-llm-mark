module Solution

open Given

type Entry =
    | Bought of decimal
    | Assembled of (PartNumber * int) list

type Catalog = private Catalog of Map<PartNumber, Entry>

module Catalog =

    let empty : Catalog = Catalog Map.empty

    let buy (price: decimal) (part: PartNumber) (catalog: Catalog) : Result<Catalog, CatalogError> =
        if price < 0m then
            Error NegativePrice
        else
            match catalog with
            | Catalog map -> Ok (Catalog (Map.add part (Bought price) map))

    let assemble (components: (PartNumber * int) list) (part: PartNumber) (catalog: Catalog) : Result<Catalog, CatalogError> =
        if List.isEmpty components then
            Error NoComponents
        else
            match components |> List.tryFind (fun (_, qty) -> qty < 1) with
            | Some (badPart, _) -> Error (InvalidQuantity badPart)
            | None ->
                match catalog with
                | Catalog map ->
                    match components |> List.tryFind (fun (p, _) -> not (Map.containsKey p map)) with
                    | Some (unknownPart, _) -> Error (UnknownPart unknownPart)
                    | None ->
                        // Find a path from some component to `part` following existing
                        // dependencies. Existing catalog is acyclic, so visited pruning is safe.
                        let mutable found : (PartNumber list) option = None
                        let visited = System.Collections.Generic.HashSet<PartNumber>()
                        let parent = System.Collections.Generic.Dictionary<PartNumber, PartNumber>()
                        let queue = System.Collections.Generic.Queue<PartNumber>()
                        // Seed with components in order; parent of a seed is itself as marker.
                        for (p, _) in components do
                            if visited.Add p then
                                parent.[p] <- p
                                queue.Enqueue p
                        while found.IsNone && queue.Count > 0 do
                            let cur = queue.Dequeue()
                            if cur = part then
                                // Reconstruct path from seed to cur via parent pointers.
                                let rec build acc node =
                                    if parent.[node] = node then node :: acc
                                    else build (node :: acc) parent.[node]
                                found <- Some (build [] cur)
                            else
                                match Map.tryFind cur map with
                                | Some (Assembled deps) ->
                                    for (dep, _) in deps do
                                        if visited.Add dep then
                                            parent.[dep] <- cur
                                            queue.Enqueue dep
                                | _ -> ()
                        match found with
                        | Some path ->
                            // path: component ... part ; cycle: part, component, ..., predecessor of part
                            // path last is part, so drop it and prepend part.
                            Error (Cycle (part :: List.take (List.length path - 1) path))
                        | None ->
                            let aggregated =
                                components
                                |> List.fold (fun acc (p, qty) ->
                                    match Map.tryFind p acc with
                                    | Some existing -> Map.add p (existing + qty) acc
                                    | None -> Map.add p qty acc) Map.empty
                                |> Map.toList
                            Ok (Catalog (Map.add part (Assembled aggregated) map))

    let cost (part: PartNumber) (catalog: Catalog) : decimal option =
        match catalog with
        | Catalog map ->
            match Map.tryFind part map with
            | None -> None
            | Some _ ->
                let memo = System.Collections.Generic.Dictionary<PartNumber, decimal>()
                let rec compute (p: PartNumber) : decimal =
                    match memo.TryGetValue p with
                    | true, v -> v
                    | _ ->
                        let v =
                            match Map.find p map with
                            | Bought price -> price
                            | Assembled deps ->
                                deps |> List.sumBy (fun (dep, qty) -> qty * compute dep)
                        memo.[p] <- v
                        v
                Some (compute part)
