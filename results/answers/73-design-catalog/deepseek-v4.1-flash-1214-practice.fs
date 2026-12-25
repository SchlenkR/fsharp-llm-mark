module Solution

open Given
open System.Collections.Generic

type private Entry =
    | Bought of decimal
    | Assembled of (PartNumber * int) list

type Catalog = private { Parts: Map<PartNumber, Entry> }

module Catalog =
    let empty : Catalog = { Parts = Map.empty }

    let buy (part: PartNumber) (price: decimal) (catalog: Catalog) : Result<Catalog, CatalogError> =
        if price < 0m then
            Error NegativePrice
        else
            Ok { catalog with Parts = Map.add part (Bought price) catalog.Parts }

    let private aggregate (components: (PartNumber * int) list) =
        let quantities = Dictionary<PartNumber, int>()
        let order = ResizeArray<PartNumber>()

        for (comp, quantity) in components do
            match quantities.TryGetValue comp with
            | true, existing -> quantities.[comp] <- existing + quantity
            | false, _ ->
                quantities.[comp] <- quantity
                order.Add comp

        [ for comp in order -> comp, quantities.[comp] ]

    let private findCycle (part: PartNumber) (components: (PartNumber * int) list) (parts: Map<PartNumber, Entry>) =
        let visited = HashSet<PartNumber>()

        let rec dfs node =
            if node = part then
                Some [ node ]
            elif not (visited.Add node) then
                None
            else
                match Map.tryFind node parts with
                | Some (Assembled children) ->
                    children
                    |> List.tryPick (fun (child, _) ->
                        match dfs child with
                        | Some path -> Some (node :: path)
                        | None -> None)
                | _ -> None

        components
        |> List.tryPick (fun (comp, _) ->
            match dfs comp with
            | Some path ->
                let withoutTarget = path |> List.rev |> List.tail |> List.rev
                Some (part :: withoutTarget)
            | None -> None)

    let assemble (part: PartNumber) (components: (PartNumber * int) list) (catalog: Catalog) : Result<Catalog, CatalogError> =
        if List.isEmpty components then
            Error NoComponents
        else
            match components |> List.tryFind (fun (_, quantity) -> quantity < 1) with
            | Some (comp, _) -> Error (InvalidQuantity comp)
            | None ->
                match components |> List.tryFind (fun (comp, _) -> not (Map.containsKey comp catalog.Parts)) with
                | Some (comp, _) -> Error (UnknownPart comp)
                | None ->
                    let aggregated = aggregate components

                    match findCycle part aggregated catalog.Parts with
                    | Some cycle -> Error (Cycle cycle)
                    | None -> Ok { catalog with Parts = Map.add part (Assembled aggregated) catalog.Parts }

    let cost (part: PartNumber) (catalog: Catalog) : decimal option =
        let memo = Dictionary<PartNumber, decimal>()

        let rec compute p =
            match memo.TryGetValue p with
            | true, value -> Some value
            | false, _ ->
                match Map.tryFind p catalog.Parts with
                | None -> None
                | Some (Bought price) ->
                    memo.[p] <- price
                    Some price
                | Some (Assembled children) ->
                    let mutable total = 0m
                    let mutable missing = false

                    for (child, quantity) in children do
                        match compute child with
                        | Some value -> total <- total + decimal quantity * value
                        | None -> missing <- true

                    if missing then
                        None
                    else
                        memo.[p] <- total
                        Some total

        compute part
