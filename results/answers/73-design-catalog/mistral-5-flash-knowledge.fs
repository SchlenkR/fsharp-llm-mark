module Solution

open System.Collections.Generic
open Given

type Catalog = private CatalogImpl of Map<PartNumber, Choice<decimal, (PartNumber * int64) list>>

module Catalog =

    let empty : Catalog =
        CatalogImpl Map.empty

    let buy (part : PartNumber) (price : decimal) (catalog : Catalog) : Result<Catalog, CatalogError> =
        if price < 0m then
            Error NegativePrice
        else
            let (CatalogImpl entries) = catalog
            Ok (CatalogImpl (Map.add part (Choice1Of2 price) entries))

    let private mergeComponents (components : (PartNumber * int) list) : (PartNumber * int64) list =
        let quantities = Dictionary<PartNumber, int64>()
        let order = ResizeArray<PartNumber>()

        for (component, quantity) in components do
            match quantities.TryGetValue component with
            | true, existing ->
                quantities.[component] <- existing + (int64 quantity)
            | false, _ ->
                quantities.Add(component, int64 quantity)
                order.Add(component)

        [ for component in order -> (component, quantities.[component]) ]

    let private findCycle
        (part : PartNumber)
        (components : (PartNumber * int64) list)
        (entries : Map<PartNumber, Choice<decimal, (PartNumber * int64) list>>) : PartNumber list option =

        let paths = Dictionary<PartNumber, PartNumber list option>()

        let rec pathToPart current =
            if current = part then
                Some []
            else
                match paths.TryGetValue current with
                | true, path -> path
                | false, _ ->
                    let path =
                        match Map.tryFind current entries with
                        | Some (Choice2Of2 children) ->
                            let rec search remaining =
                                match remaining with
                                | [] -> None
                                | (child, _) :: rest ->
                                    match pathToPart child with
                                    | Some suffix -> Some (current :: suffix)
                                    | None -> search rest

                            search children
                        | _ -> None

                    paths.[current] <- path
                    path

        let rec searchComponents remaining =
            match remaining with
            | [] -> None
            | (component, _) :: rest ->
                match pathToPart component with
                | Some path -> Some (part :: path)
                | None -> searchComponents rest

        searchComponents components

    let assemble (part : PartNumber) (components : (PartNumber * int) list) (catalog : Catalog) : Result<Catalog, CatalogError> =
        match components with
        | [] -> Error NoComponents
        | _ ->
            match List.tryFind (fun (_, quantity) -> quantity < 1) components with
            | Some (invalid, _) -> Error (InvalidQuantity invalid)
            | None ->
                let (CatalogImpl entries) = catalog

                let unknown =
                    components
                    |> List.tryFind (fun (component, _) ->
                        not (Map.containsKey component entries))

                match unknown with
                | Some (unknownPart, _) -> Error (UnknownPart unknownPart)
                | None ->
                    let merged = mergeComponents components

                    match findCycle part merged entries with
                    | Some cycle -> Error (Cycle cycle)
                    | None ->
                        Ok (CatalogImpl (Map.add part (Choice2Of2 merged) entries))

    let cost (part : PartNumber) (catalog : Catalog) : decimal option =
        let (CatalogImpl entries) = catalog
        let cache = Dictionary<PartNumber, decimal option>()

        let rec costOf current =
            match cache.TryGetValue current with
            | true, cached -> cached
            | false, _ ->
                let result =
                    match Map.tryFind current entries with
                    | None -> None
                    | Some (Choice1Of2 price) -> Some price
                    | Some (Choice2Of2 components) ->
                        let mutable total = 0m
                        let mutable missing = false

                        for (component, quantity) in components do
                            if not missing then
                                match costOf component with
                                | Some componentCost ->
                                    total <- total + (decimal quantity * componentCost)
                                | None ->
                                    missing <- true

                        if missing then None else Some total

                cache.[current] <- result
                result

        costOf part
