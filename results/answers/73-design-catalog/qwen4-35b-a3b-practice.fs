module Solution

open Given
open System.Collections.Generic

type internal Entry =
    | Bought of decimal
    | Assembled of (PartNumber * int) list

type Catalog internal (entries: Map<PartNumber, Entry>) =
    member internal _.Entries = entries

module Catalog =

    /// The catalog with no parts.
    let empty = Catalog Map.empty

    /// Enters a part as bought for a price.
    let buy (part: PartNumber) (price: decimal) (catalog: Catalog) : Result<Catalog, CatalogError> =
        if price < 0m then Error NegativePrice
        else Ok (Catalog (catalog.Entries |> Map.add part (Bought price)))

    /// Looks for a path from any component to the part being entered.
    /// Returns the cycle as [target; ...] where each part contains the next
    /// and the last contains the first, or None when there is none.
    let private findCycle (catalog: Catalog) (target: PartNumber) (components: (PartNumber * int) list) =
        let visited = HashSet<PartNumber>()
        let rec dfs (node: PartNumber) : PartNumber list option =
            if node = target then Some [node]
            elif visited.Contains node then None
            else
                visited.Add node |> ignore
                match catalog.Entries |> Map.tryFind node with
                | Some (Assembled comps) ->
                    comps |> List.tryPick (fun (c, _) -> dfs c) |> Option.map (fun rest -> node :: rest)
                | _ -> None
        components
        |> List.tryPick (fun (c, _) -> dfs c)
        |> Option.map (fun path -> target :: List.take (List.length path - 1) path)

    /// Enters a part as assembled from its components.
    let assemble (part: PartNumber) (components: (PartNumber * int) list) (catalog: Catalog) : Result<Catalog, CatalogError> =
        match components with
        | [] -> Error NoComponents
        | comps ->
            match comps |> List.tryFind (fun (_, q) -> q < 1) with
            | Some (p, _) -> Error (InvalidQuantity p)
            | None ->
                match comps |> List.tryFind (fun (p, _) -> not (catalog.Entries.ContainsKey p)) with
                | Some (p, _) -> Error (UnknownPart p)
                | None ->
                    match findCycle catalog part comps with
                    | Some cycle -> Error (Cycle cycle)
                    | None ->
                        let merged =
                            comps
                            |> List.groupBy fst
                            |> List.map (fun (p, group) -> (p, group |> List.sumBy snd))
                        Ok (Catalog (catalog.Entries |> Map.add part (Assembled merged)))

    /// The cost of a part: its price, or the sum over its components of
    /// quantity times cost. None when the part is not in the catalog.
    let cost (part: PartNumber) (catalog: Catalog) : decimal option =
        let cache = Dictionary<PartNumber, decimal option>()
        let rec go (p: PartNumber) : decimal option =
            match cache.TryGetValue p with
            | true, value -> value
            | _ ->
                let result =
                    match Map.tryFind p catalog.Entries with
                    | None -> None
                    | Some (Bought price) -> Some price
                    | Some (Assembled comps) ->
                        let mutable total = 0m
                        let mutable complete = true
                        for (c, q) in comps do
                            match go c with
                            | Some x -> total <- total + decimal q * x
                            | None -> complete <- false
                        if complete then Some total else None
                cache.[p] <- result
                result
        go part
