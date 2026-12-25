module Solution

open Given
open System.Collections.Generic

type private Entry =
    | Bought of decimal
    | Assembled of (PartNumber * int64) list

type Catalog = private {
    Entries: Map<PartNumber, Entry>
}

module Catalog =

    let empty : Catalog = { Entries = Map.empty }

    let private normalizeComponents (components: (PartNumber * int) list) =
        let reverseOrder, quantities =
            components
            |> List.fold (fun (order, accumulated) (partNumber, quantity) ->
                let quantity = int64 quantity
                match Map.tryFind partNumber accumulated with
                | Some previous ->
                    order, Map.add partNumber (previous + quantity) accumulated
                | None ->
                    partNumber :: order, Map.add partNumber quantity accumulated)
                ([], Map.empty)

        reverseOrder
        |> List.rev
        |> List.map (fun partNumber -> partNumber, Map.find partNumber quantities)

    let private findCycle
        (part: PartNumber)
        (components: (PartNumber * int64) list)
        (entries: Map<PartNumber, Entry>) =
        // A new part has no incoming edges, so it cannot close a cycle.
        if not (Map.containsKey part entries) then
            None
        else
            // Cache a path to the part being replaced for every visited part.
            // The cached path excludes that final part.
            let paths = Dictionary<PartNumber, PartNumber list option>()

            let rec pathToTarget current =
                if current = part then
                    Some []
                else
                    match paths.TryGetValue current with
                    | true, cached -> cached
                    | false, _ ->
                        let result =
                            match Map.tryFind current entries with
                            | Some (Assembled currentComponents) ->
                                currentComponents
                                |> List.tryPick (fun (next, _) ->
                                    match pathToTarget next with
                                    | Some path -> Some (current :: path)
                                    | None -> None)
                            | Some (Bought _) | None -> None

                        paths.[current] <- result
                        result

            components
            |> List.tryPick (fun (componentPart, _) ->
                pathToTarget componentPart
                |> Option.map (fun path -> part :: path))

    let buy (part: PartNumber) (price: decimal) (catalog: Catalog) : Result<Catalog, CatalogError> =
        if price < 0m then
            Error NegativePrice
        else
            match catalog with
            | { Entries = entries } ->
                Ok { Entries = Map.add part (Bought price) entries }

    let assemble
        (part: PartNumber)
        (components: (PartNumber * int) list)
        (catalog: Catalog)
        : Result<Catalog, CatalogError> =
        match catalog with
        | { Entries = entries } ->
            if List.isEmpty components then
                Error NoComponents
            else
                match List.tryFind (fun (_, quantity) -> quantity < 1) components with
                | Some (partNumber, _) ->
                    Error (InvalidQuantity partNumber)
                | None ->
                    match List.tryFind (fun (partNumber, _) ->
                        not (Map.containsKey partNumber entries)) components with
                    | Some (partNumber, _) ->
                        Error (UnknownPart partNumber)
                    | None ->
                        let normalized = normalizeComponents components
                        match findCycle part normalized entries with
                        | Some cycle -> Error (Cycle cycle)
                        | None ->
                            Ok { Entries = Map.add part (Assembled normalized) entries }

    let cost (part: PartNumber) (catalog: Catalog) : decimal option =
        match catalog with
        | { Entries = entries } ->
            match Map.tryFind part entries with
            | None -> None
            | Some _ ->
                let costs = Dictionary<PartNumber, decimal>()

                let rec calculate current =
                    match costs.TryGetValue current with
                    | true, cached -> cached
                    | false, _ ->
                        let value =
                            match Map.find current entries with
                            | Bought price -> price
                            | Assembled components ->
                                components
                                |> List.fold (fun total (componentPart, quantity) ->
                                    total + decimal quantity * calculate componentPart) 0m

                        costs.[current] <- value
                        value

                Some (calculate part)
