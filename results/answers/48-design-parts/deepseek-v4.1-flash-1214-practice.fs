module Solution

open Given
open System.Collections.Generic

type private Entry =
    | Bought of decimal
    | Assembled of (PartNumber * int) list

type Catalog = private CatalogData of Map<PartNumber, Entry>

module Catalog =

    let empty : Catalog = CatalogData Map.empty

    let private entries (CatalogData m) = m

    let buy (price: decimal) (part: PartNumber) (catalog: Catalog) : Result<Catalog, CatalogError> =
        if price < 0m then
            Error NegativePrice
        else
            let m = entries catalog
            Ok (CatalogData (Map.add part (Bought price) m))

    let private combine (components: (PartNumber * int) list) : (PartNumber * int) list =
        let order = ResizeArray<PartNumber>()
        let totals = Dictionary<PartNumber, int>()

        for (p, q) in components do
            match totals.TryGetValue p with
            | true, existing -> totals.[p] <- existing + q
            | false, _ ->
                totals.[p] <- q
                order.Add p

        [ for p in order -> p, totals.[p] ]

    let private findCyclePath
        (m: Map<PartNumber, Entry>)
        (part: PartNumber)
        (components: (PartNumber * int) list)
        : PartNumber list option =
        let visited = HashSet<PartNumber>()

        let rec dfs (current: PartNumber) : PartNumber list option =
            if current = part then
                Some [ current ]
            elif visited.Contains current then
                None
            else
                visited.Add current |> ignore

                match Map.tryFind current m with
                | Some (Assembled children) ->
                    let rec loop cs =
                        match cs with
                        | [] -> None
                        | (child, _) :: rest ->
                            match dfs child with
                            | Some path -> Some (current :: path)
                            | None -> loop rest

                    loop children
                | _ -> None

        let rec check cs =
            match cs with
            | [] -> None
            | (comp, _) :: rest ->
                match dfs comp with
                | Some path -> Some path
                | None -> check rest

        check components

    let assemble
        (components: (PartNumber * int) list)
        (part: PartNumber)
        (catalog: Catalog)
        : Result<Catalog, CatalogError> =
        if List.isEmpty components then
            Error NoComponents
        else
            match components |> List.tryFind (fun (_, quantity) -> quantity < 1) with
            | Some (badPart, _) -> Error (InvalidQuantity badPart)
            | None ->
                let m = entries catalog

                match components |> List.tryFind (fun (comp, _) -> not (Map.containsKey comp m)) with
                | Some (unknown, _) -> Error (UnknownPart unknown)
                | None ->
                    match findCyclePath m part components with
                    | Some path ->
                        let withoutTarget =
                            match List.rev path with
                            | _ :: revRest -> List.rev revRest
                            | [] -> []

                        Error (Cycle (part :: withoutTarget))
                    | None ->
                        let combined = combine components
                        Ok (CatalogData (Map.add part (Assembled combined) m))

    let cost (part: PartNumber) (catalog: Catalog) : decimal option =
        let m = entries catalog

        if not (Map.containsKey part m) then
            None
        else
            let memo = Dictionary<PartNumber, decimal>()

            let rec compute (p: PartNumber) : decimal =
                match memo.TryGetValue p with
                | true, value -> value
                | false, _ ->
                    let value =
                        match Map.find p m with
                        | Bought price -> price
                        | Assembled components ->
                            components
                            |> List.sumBy (fun (comp, quantity) -> decimal quantity * compute comp)

                    memo.[p] <- value
                    value

            Some (compute part)
