module Solution

open System.Collections.Generic
open Given

type Catalog private (prices: Map<PartNumber, decimal>, components: Map<PartNumber, (PartNumber * int) list>) =

    static member internal Create(prices: Map<PartNumber, decimal>, components: Map<PartNumber, (PartNumber * int) list>) =
        Catalog(prices, components)

    member internal _.Prices = prices
    member internal _.Components = components

let private makeCatalog = Catalog.Create

module Catalog =

    let empty = makeCatalog Map.empty Map.empty

    let private isKnown (catalog: Catalog) (part: PartNumber) =
        catalog.Prices.ContainsKey part || catalog.Components.ContainsKey part

    let private combine (parts: (PartNumber * int) list) : (PartNumber * int) list =
        let add (acc: Map<PartNumber, int>) (part, quantity) =
            match Map.tryFind part acc with
            | Some existing -> Map.add part (existing + quantity) acc
            | None -> Map.add part quantity acc
        List.fold add Map.empty parts |> Map.toList

    let private findCycle (part: PartNumber) (parts: (PartNumber * int) list) (catalog: Catalog) =
        if List.exists (fun (p, _) -> p = part) parts then
            Some [ part ]
        else
            let graph = Map.remove part catalog.Components
            let visited = HashSet<PartNumber>()
            let parents = Dictionary<PartNumber, PartNumber>()
            let queue = Queue<PartNumber>()
            for (p, _) in parts do
                if visited.Add p then
                    queue.Enqueue p
            let mutable found = None
            while queue.Count > 0 && found.IsNone do
                let node = queue.Dequeue()
                match Map.tryFind node graph with
                | Some children ->
                    for (child, _) in children do
                        if child = part then
                            found <- Some node
                        elif visited.Add child then
                            parents.[child] <- node
                            queue.Enqueue child
                | None -> ()
            match found with
            | None -> None
            | Some node ->
                let rec back current acc =
                    let acc = current :: acc
                    if parents.ContainsKey current then
                        back parents.[current] acc
                    else
                        acc
                Some (part :: back node [])

    let buy (price: decimal) (part: PartNumber) (catalog: Catalog) : Result<Catalog, CatalogError> =
        if price < 0m then
            Error NegativePrice
        else
            Ok (makeCatalog (Map.add part price catalog.Prices) (Map.remove part catalog.Components))

    let assemble (parts: (PartNumber * int) list) (part: PartNumber) (catalog: Catalog) : Result<Catalog, CatalogError> =
        match parts with
        | [] -> Error NoComponents
        | _ ->
            match List.tryPick (fun (p, q) -> if q < 1 then Some (InvalidQuantity p) else None) parts with
            | Some error -> Error error
            | None ->
                match List.tryPick (fun (p, _) -> if isKnown catalog p then None else Some (UnknownPart p)) parts with
                | Some error -> Error error
                | None ->
                    let merged = combine parts
                    match findCycle part merged catalog with
                    | Some cycle -> Error (Cycle cycle)
                    | None -> Ok (makeCatalog catalog.Prices (Map.add part merged catalog.Components))

    let cost (part: PartNumber) (catalog: Catalog) : decimal option =
        if not (isKnown catalog part) then
            None
        else
            let memo = Dictionary<PartNumber, decimal>()
            let rec value (p: PartNumber) =
                if memo.ContainsKey p then
                    memo.[p]
                else
                    match Map.tryFind p catalog.Prices with
                    | Some price -> price
                    | None ->
                        match Map.tryFind p catalog.Components with
                        | Some parts ->
                            let total = List.fold (fun acc (c, q) -> acc + decimal q * value c) 0m parts
                            memo.[p] <- total
                            total
                        | None -> 0m
            Some (value part)
