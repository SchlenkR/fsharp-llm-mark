module Solution

open System.Collections.Generic
open Given

type private CatalogEntry =
    | Bought of decimal
    | Assembled of (PartNumber * int) list

type Catalog private =
    { entries: Map<PartNumber, CatalogEntry> }

module Catalog =
    let empty: Catalog =
        { entries = Map.empty }

    let buy (price: decimal) (part: PartNumber) (catalog: Catalog) : Result<Catalog, CatalogError> =
        if price < 0M then
            Error NegativePrice
        else
            { entries = Map.add part (Bought price) catalog.entries }
            |> Ok

    let assemble
        (components: (PartNumber * int) list)
        (part: PartNumber)
        (catalog: Catalog) : Result<Catalog, CatalogError> =
        match components with
        | [] -> Error NoComponents
        | _ ->
            match List.tryFind (fun (_, quantity) -> quantity < 1) components with
            | Some (invalidPart, _) -> Error (InvalidQuantity invalidPart)
            | None ->
                match List.tryFind (fun (component, _) -> not (Map.containsKey component catalog.entries)) components with
                | Some (unknownPart, _) -> Error (UnknownPart unknownPart)
                | None ->
                    let quantities, order =
                        components
                        |> List.fold (fun (quantities, order) (component, quantity) ->
                            match Map.tryFind component quantities with
                            | Some previous ->
                                Map.add component (previous + quantity) quantities, order
                            | None ->
                                Map.add component quantity quantities, component :: order)
                            (Map.empty, [])

                    let aggregated =
                        order
                        |> List.rev
                        |> List.map (fun component -> component, Map.find component quantities)

                    let visited = HashSet<PartNumber>()

                    let rec search pathReversed current =
                        if not (visited.Add current) then
                            None
                        else
                            let dependencies =
                                match Map.tryFind current catalog.entries with
                                | Some (Assembled deps) -> deps
                                | _ -> []

                            dependencies
                            |> List.tryPick (fun (dependency, _) ->
                                if dependency = part then
                                    Some (List.rev pathReversed)
                                elif visited.Contains dependency then
                                    None
                                else
                                    search (dependency :: pathReversed) dependency)

                    let cycle =
                        aggregated
                        |> List.tryPick (fun (component, _) ->
                            if component = part then
                                Some [part]
                            elif visited.Contains component then
                                None
                            else
                                search [component; part] component)

                    match cycle with
                    | Some cycleParts -> Error (Cycle cycleParts)
                    | None ->
                        { entries = Map.add part (Assembled aggregated) catalog.entries }
                        |> Ok

    let cost (part: PartNumber) (catalog: Catalog) : decimal option =
        let memo = Dictionary<PartNumber, decimal>()

        let rec visit current =
            match memo.TryGetValue current with
            | true, cached -> Some cached
            | false, _ ->
                match Map.tryFind current catalog.entries with
                | None -> None
                | Some (Bought price) ->
                    memo.[current] <- price
                    Some price
                | Some (Assembled components) ->
                    let rec sumComponents remaining total =
                        match remaining with
                        | [] ->
                            memo.[current] <- total
                            Some total
                        | (component, quantity) :: rest ->
                            match visit component with
                            | Some componentCost ->
                                sumComponents rest (total + decimal quantity * componentCost)
                            | None -> None

                    sumComponents components 0M

        visit part
