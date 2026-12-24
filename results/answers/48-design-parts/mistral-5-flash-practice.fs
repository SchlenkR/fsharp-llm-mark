module Solution

open System.Collections.Generic
open Given

type private Entry =
    | Bought of decimal
    | Assembled of (PartNumber * int) list

type Catalog = private | Catalog of Map<PartNumber, Entry>

module Catalog =
    let empty : Catalog = Catalog Map.empty

    let buy (price: decimal) (part: PartNumber) (Catalog entries) : Result<Catalog, CatalogError> =
        if price < 0m then
            Error NegativePrice
        else
            Catalog (Map.add part (Bought price) entries) |> Ok

    let private mergeComponents components =
        let order, quantities =
            components
            |> List.fold (fun (order, quantities) (part, quantity) ->
                match Map.tryFind part quantities with
                | Some previous ->
                    order, Map.add part (previous + quantity) quantities
                | None ->
                    part :: order, Map.add part quantity quantities)
                ([], Map.empty)

        order
        |> List.rev
        |> List.map (fun part -> part, Map.find part quantities)

    let private findCycle part components entries =
        let visited = HashSet<PartNumber>()

        let rec search current reversePath =
            if current = part then
                // reversePath ends in a second occurrence of part; the error
                // names each part on the cycle only once.
                Some (reversePath |> List.tail |> List.rev)
            elif visited.Contains current then
                None
            else
                visited.Add current |> ignore
                match Map.tryFind current entries with
                | Some (Assembled children) ->
                    children
                    |> List.tryPick (fun (child, _) ->
                        search child (child :: reversePath))
                | Some (Bought _)
                | None -> None

        components
        |> List.tryPick (fun (component, _) ->
            search component (component :: [part]))

    let assemble (components: (PartNumber * int) list) (part: PartNumber) (Catalog entries) : Result<Catalog, CatalogError> =
        if List.isEmpty components then
            Error NoComponents
        else
            match components |> List.tryFind (fun (_, quantity) -> quantity < 1) with
            | Some (invalid, _) -> Error (InvalidQuantity invalid)
            | None ->
                match components |> List.tryFind (fun (component, _) ->
                    not (Map.containsKey component entries)) with
                | Some (unknown, _) -> Error (UnknownPart unknown)
                | None ->
                    let merged = mergeComponents components
                    // A newly added part cannot occur in any existing assembly.
                    // When replacing a part, look for a path back to it.
                    let cycle =
                        if Map.containsKey part entries then
                            findCycle part merged entries
                        else
                            None
                    match cycle with
                    | Some parts -> Error (Cycle parts)
                    | None ->
                        Catalog (Map.add part (Assembled merged) entries) |> Ok

    let cost (part: PartNumber) (Catalog entries) : decimal option =
        if not (Map.containsKey part entries) then
            None
        else
            let cache = Dictionary<PartNumber, decimal>()

            let rec evaluate current =
                match cache.TryGetValue current with
                | true, value -> value
                | false, _ ->
                    let value =
                        match Map.find current entries with
                        | Bought price -> price
                        | Assembled components ->
                            components
                            |> List.sumBy (fun (component, quantity) ->
                                decimal quantity * evaluate component)
                    cache.Add(current, value)
                    value

            Some (evaluate part)
