module Solution

open Given
open System.Collections.Generic

type private Entry =
    | Bought of decimal
    | Assembled of (PartNumber * int) list

type Catalog = private CatalogData of Map<PartNumber, Entry>

module Catalog =
    let empty : Catalog = CatalogData Map.empty

    let buy (part: PartNumber) (price: decimal) (catalog: Catalog) : Result<Catalog, CatalogError> =
        if price < 0m then
            Error NegativePrice
        else
            let (CatalogData parts) = catalog
            Ok (CatalogData (Map.add part (Bought price) parts))

    let assemble (part: PartNumber) (components: (PartNumber * int) list) (catalog: Catalog) : Result<Catalog, CatalogError> =
        if List.isEmpty components then
            Error NoComponents
        else
            match List.tryFind (fun (_, quantity) -> quantity < 1) components with
            | Some (component, _) -> Error (InvalidQuantity component)
            | None ->
                let (CatalogData parts) = catalog
                match List.tryFind (fun (component, _) -> not (Map.containsKey component parts)) components with
                | Some (component, _) -> Error (UnknownPart component)
                | None ->
                    let aggregated =
                        components
                        |> List.fold (fun acc (component, quantity) ->
                            let newQuantity =
                                match Map.tryFind component acc with
                                | Some existing -> existing + quantity
                                | None -> quantity
                            Map.add component newQuantity acc) Map.empty
                        |> Map.toList

                    let cycle =
                        if Map.containsKey part parts then
                            let memo = Dictionary<PartNumber, PartNumber list option>()
                            let rec findPath (node: PartNumber) : PartNumber list option =
                                if node = part then
                                    Some []
                                else
                                    match memo.TryGetValue node with
                                    | true, result -> result
                                    | _ ->
                                        let result =
                                            match Map.tryFind node parts with
                                            | Some (Assembled children) ->
                                                children
                                                |> List.tryPick (fun (child, _) ->
                                                    findPath child
                                                    |> Option.map (fun path -> node :: path))
                                            | _ -> None
                                        memo.[node] <- result
                                        result
                            aggregated
                            |> List.tryPick (fun (component, _) ->
                                findPath component
                                |> Option.map (fun path -> part :: path))
                        else
                            None

                    match cycle with
                    | Some cycleParts -> Error (Cycle cycleParts)
                    | None ->
                        Ok (CatalogData (Map.add part (Assembled aggregated) parts))

    let cost (part: PartNumber) (catalog: Catalog) : decimal option =
        let (CatalogData parts) = catalog
        if not (Map.containsKey part parts) then
            None
        else
            let memo = Dictionary<PartNumber, decimal>()
            let rec costOf (p: PartNumber) : decimal option =
                match memo.TryGetValue p with
                | true, value -> Some value
                | _ ->
                    match Map.tryFind p parts with
                    | None -> None
                    | Some (Bought price) ->
                        memo.[p] <- price
                        Some price
                    | Some (Assembled children) ->
                        let rec sum acc remaining =
                            match remaining with
                            | [] -> Some acc
                            | (child, quantity) :: rest ->
                                match costOf child with
                                | Some childCost ->
                                    sum (acc + decimal quantity * childCost) rest
                                | None -> None
                        match sum 0m children with
                        | Some total ->
                            memo.[p] <- total
                            Some total
                        | None -> None
            costOf part
