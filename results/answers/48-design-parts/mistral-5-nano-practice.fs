module Solution

open System.Collections.Generic
open Given

type private Entry =
    | Bought of decimal
    | Assembled of (PartNumber * int64) list

type Catalog = private { Entries: Map<PartNumber, Entry> }

module Catalog =
    let empty: Catalog =
        { Entries = Map.empty }

    let buy (price: decimal) (part: PartNumber) (catalog: Catalog): Result<Catalog, CatalogError> =
        if price < 0m then
            Error NegativePrice
        else
            Ok { catalog with Entries = Map.add part (Bought price) catalog.Entries }

    let assemble (components: (PartNumber * int) list) (part: PartNumber) (catalog: Catalog): Result<Catalog, CatalogError> =
        match components with
        | [] -> Error NoComponents
        | _ ->
            match List.tryFind (fun (_, quantity) -> quantity < 1) components with
            | Some (partNumber, _) -> Error (InvalidQuantity partNumber)
            | None ->
                match List.tryFind (fun (partNumber, _) -> not (Map.containsKey partNumber catalog.Entries)) components with
                | Some (partNumber, _) -> Error (UnknownPart partNumber)
                | None ->
                    let aggregated, order =
                        components
                        |> List.fold (fun (quantities, order) (partNumber, quantity) ->
                            let quantity = int64 quantity
                            match Map.tryFind partNumber quantities with
                            | Some previous ->
                                Map.add partNumber (previous + quantity) quantities, order
                            | None ->
                                Map.add partNumber quantity quantities, partNumber :: order) (Map.empty, [])
                    let components = order |> List.rev |> List.map (fun partNumber -> partNumber, Map.find partNumber aggregated)

                    let visited = HashSet<PartNumber>()
                    let rec findPath current =
                        if current = part then
                            Some []
                        elif visited.Add current then
                            match Map.tryFind current catalog.Entries with
                            | Some (Assembled nextComponents) ->
                                nextComponents
                                |> List.tryPick (fun (next, _) ->
                                    findPath next |> Option.map (fun path -> current :: path))
                            | _ -> None
                        else
                            None

                    let rec findCycle remaining =
                        match remaining with
                        | [] -> None
                        | (partNumber, _) :: rest ->
                            match findPath partNumber with
                            | Some path -> Some (part :: path)
                            | None -> findCycle rest

                    match findCycle components with
                    | Some cycle -> Error (Cycle cycle)
                    | None ->
                        let entry = Assembled components
                        Ok { catalog with Entries = Map.add part entry catalog.Entries }

    let cost (part: PartNumber) (catalog: Catalog): decimal option =
        match Map.tryFind part catalog.Entries with
        | None -> None
        | Some _ ->
            let memo = Dictionary<PartNumber, decimal>()
            let rec compute current =
                match memo.TryGetValue current with
                | true, value -> value
                | false, _ ->
                    let value =
                        match Map.find current catalog.Entries with
                        | Bought price -> price
                        | Assembled components ->
                            components
                            |> List.sumBy (fun (partNumber, quantity) ->
                                decimal quantity * compute partNumber)
                    memo[current] <- value
                    value
            Some (compute part)
