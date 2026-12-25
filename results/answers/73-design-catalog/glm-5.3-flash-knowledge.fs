module Solution

open Given
open System.Collections.Generic

// One entry per part: either bought for a price, or assembled from other
// parts with a quantity each. Components that appear more than once are
// merged into one with their quantities added up.
type Entry =
    | Bought of decimal
    | Assembled of (PartNumber * int) list

// Maps every known part to its entry. The union case is private, so a catalog
// can only come from Catalog.empty, Catalog.buy and Catalog.assemble, which
// keep it free of cycles and of missing components.
type Catalog = private Parts of Map<PartNumber, Entry>

module Catalog =

    // A catalog with no parts.
    let empty : Catalog =
        Parts Map.empty

    // Enters a part as bought for the given price, replacing any existing
    // entry for it.
    let buy (part : PartNumber) (price : decimal) (catalog : Catalog) : Result<Catalog, CatalogError> =
        if price < 0m then
            Error NegativePrice
        else
            let (Parts entries) = catalog
            Ok (Parts (Map.add part (Bought price) entries))

    // Enters a part as assembled from the given components, replacing any
    // existing entry for it.
    let assemble (part : PartNumber) (components : (PartNumber * int) list) (catalog : Catalog) : Result<Catalog, CatalogError> =
        match components with
        | [] ->
            Error NoComponents
        | _ ->
            match components |> List.tryFind (fun (_, quantity) -> quantity < 1) with
            | Some (bad, _) ->
                Error (InvalidQuantity bad)
            | None ->
                let (Parts entries) = catalog
                match components |> List.tryFind (fun (name, _) -> not (Map.containsKey name entries)) with
                | Some (missing, _) ->
                    Error (UnknownPart missing)
                | None ->
                    let merged =
                        components
                        |> List.groupBy fst
                        |> List.map (fun (name, occurrences) -> (name, List.sumBy snd occurrences))

                    // The part being entered expands to its new components, every
                    // other part to the components it already has.
                    let componentsOf current =
                        if current = part then merged
                        else
                            match Map.find current entries with
                            | Bought _ -> []
                            | Assembled children -> children

                    // Depth-first search in which every part is entered at most
                    // once, so sharing cannot slow it down. The path from the part
                    // being entered down to the current part is the cycle to
                    // report as soon as the current part contains the part being
                    // entered again.
                    let rec findCycle (visited : HashSet<PartNumber>) (path : PartNumber list) (current : PartNumber) : PartNumber list option =
                        componentsOf current
                        |> List.tryPick (fun (next, _) ->
                            if next = part then Some (List.rev path)
                            elif visited.Add next then findCycle visited (next :: path) next
                            else None)

                    match findCycle (HashSet<PartNumber>()) [ part ] part with
                    | Some cycle ->
                        Error (Cycle cycle)
                    | None ->
                        Ok (Parts (Map.add part (Assembled merged) entries))

    // The price of a bought part, or the sum of quantity times cost over the
    // components of an assembled part. None for a part that is not in the
    // catalog.
    let cost (part : PartNumber) (catalog : Catalog) : decimal option =
        let (Parts entries) = catalog
        match Map.tryFind part entries with
        | None ->
            None
        | Some _ ->
            // Every part is costed at most once per call, however often it is
            // shared, so deeply nested shared parts stay cheap.
            let memo = Dictionary<PartNumber, decimal>()
            let rec compute current : decimal =
                match memo.TryGetValue current with
                | true, known ->
                    known
                | false, _ ->
                    let value =
                        match Map.find current entries with
                        | Bought price ->
                            price
                        | Assembled children ->
                            children
                            |> List.sumBy (fun (quantity, name) -> decimal quantity * compute name)
                    memo.[current] <- value
                    value
            Some (compute part)
