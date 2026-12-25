module Solution

open Given
open System.Collections.Generic

type private Entry =
    | Bought of decimal
    | Assembled of (PartNumber * int64) list

type Catalog = private {
        Entries: Map<PartNumber, Entry>
        Costs: Map<PartNumber, decimal>
    }

module Catalog =

    let private calculateCosts (entries: Map<PartNumber, Entry>) =
        let calculated = Dictionary<PartNumber, decimal>()

        let rec costOf part =
            match calculated.TryGetValue part with
            | true, value -> value
            | false, _ ->
                let value =
                    match Map.find part entries with
                    | Bought price -> price
                    | Assembled components ->
                        components
                        |> List.fold (fun total (componentPart, quantity) ->
                            total + decimal quantity * costOf componentPart) 0m
                calculated[part] <- value
                value

        entries
        |> Map.fold (fun all part _ -> Map.add part (costOf part) all) Map.empty

    let private make entries : Catalog =
        {
            Entries = entries
            Costs = calculateCosts entries
        }

    let private addNew part entry cost (catalog: Catalog) : Catalog =
        {
            Entries = Map.add part entry catalog.Entries
            Costs = Map.add part cost catalog.Costs
        }

    let empty: Catalog =
        {
            Entries = Map.empty
            Costs = Map.empty
        }

    let buy (part: PartNumber) (price: decimal) (catalog: Catalog) : Result<Catalog, CatalogError> =
        if price < 0m then
            Error NegativePrice
        else if Map.containsKey part catalog.Entries then
            let entries = Map.add part (Bought price) catalog.Entries
            Ok(make entries)
        else
            Ok(addNew part (Bought price) price catalog)

    let private combine (components: (PartNumber * int) list) : (PartNumber * int64) list =
        let rec loop remaining totals order =
            match remaining with
            | [] ->
                order
                |> List.rev
                |> List.map (fun part -> part, Map.find part totals)
            | (part, quantity) :: rest ->
                match Map.tryFind part totals with
                | Some previous ->
                    loop rest (Map.add part (previous + int64 quantity) totals) order
                | None ->
                    loop rest (Map.add part (int64 quantity) totals) (part :: order)

        loop components Map.empty []

    let private findCycle part entries components =
        let visited = HashSet<PartNumber>()

        let rec search current =
            if current = part then
                Some []
            elif not (visited.Add current) then
                None
            else
                match Map.tryFind current entries with
                | Some(Assembled nextComponents) ->
                    nextComponents
                    |> List.tryPick (fun (next, _) ->
                        search next |> Option.map (fun rest -> current :: rest))
                | _ -> None

        let rec searchComponents remaining =
            match remaining with
            | [] -> None
            | (componentPart, _) :: rest ->
                match search componentPart with
                | Some path -> Some(part :: path)
                | None -> searchComponents rest

        searchComponents components

    let assemble (part: PartNumber) (components: (PartNumber * int) list) (catalog: Catalog) :
            Result<Catalog, CatalogError> =
        match components with
        | [] -> Error NoComponents
        | _ ->
            match List.tryFind (fun (_, quantity) -> quantity < 1) components with
            | Some(componentPart, _) -> Error(InvalidQuantity componentPart)
            | None ->
                match List.tryFind (fun (componentPart, _) ->
                    not (Map.containsKey componentPart catalog.Entries)) components with
                | Some(componentPart, _) -> Error(UnknownPart componentPart)
                | None ->
                    let combined = combine components
                    if not (Map.containsKey part catalog.Entries) then
                        // A new part cannot already be used by another entry.
                        let newCost =
                            combined
                            |> List.fold (fun total (componentPart, quantity) ->
                                total + decimal quantity * Map.find componentPart catalog.Costs) 0m
                        Ok(addNew part (Assembled combined) newCost catalog)
                    else
                        match findCycle part catalog.Entries combined with
                        | Some cycle -> Error(Cycle cycle)
                        | None ->
                            let entries = Map.add part (Assembled combined) catalog.Entries
                            Ok(make entries)

    let cost (part: PartNumber) (catalog: Catalog) : decimal option =
        Map.tryFind part catalog.Costs
