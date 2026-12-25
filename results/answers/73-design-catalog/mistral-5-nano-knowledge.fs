module Solution

open Given
open System.Collections.Generic

type CatalogEntry =
    | Bought of decimal
    | Assembled of (PartNumber * int64) list

type Catalog = private
    | CatalogImpl of Map<PartNumber, CatalogEntry>

module Catalog =
    let private normalize
        (components: (PartNumber * int) list) : (PartNumber * int64) list =
        let totals, order =
            List.fold
                (fun (totals, order) (component, quantity) ->
                    match Map.tryFind component totals with
                    | Some previous ->
                        (Map.add component (previous + int64 quantity) totals, order)
                    | None ->
                        (Map.add component (int64 quantity) totals, component :: order))
                (Map.empty<PartNumber, int64>, [])
                components
        order
        |> List.rev
        |> List.map (fun component -> (component, Map.find component totals))

    let private findCycle
        (part: PartNumber)
        (components: (PartNumber * int64) list)
        (entries: Map<PartNumber, CatalogEntry>) : PartNumber list option =
        let reachesMemo = Dictionary<PartNumber, bool>()

        let rec reaches (current: PartNumber) : bool =
            if current = part then
                true
            else
                match reachesMemo.TryGetValue(current) with
                | (true, value) -> value
                | _ ->
                    let value =
                        match Map.tryFind current entries with
                        | Some (Assembled outgoing) ->
                            List.exists (fun (component, _) -> reaches component) outgoing
                        | _ ->
                            false
                    reachesMemo.[current] <- value
                    value

        let rec buildPath (current: PartNumber) (reversedPath: PartNumber list) :
            PartNumber list option =
            if current = part then
                Some (List.rev reversedPath)
            else
                let next =
                    match Map.tryFind current entries with
                    | Some (Assembled outgoing) ->
                        List.tryPick
                            (fun (component, _) ->
                                if reaches component then Some component else None)
                            outgoing
                    | _ ->
                        None
                match next with
                | Some nextPart ->
                    buildPath nextPart (current :: reversedPath)
                | None ->
                    None

        List.tryPick
            (fun (component, _) ->
                if component = part then
                    Some [part]
                elif reaches component then
                    match buildPath component [] with
                    | Some path ->
                        Some (part :: path)
                    | None ->
                        None
                else
                    None)
            components

    let empty : Catalog =
        CatalogImpl (Map.empty<PartNumber, CatalogEntry>)

    let buy (part: PartNumber) (price: decimal) (catalog: Catalog) :
        Result<Catalog, CatalogError> =
        if price < 0m then
            Error NegativePrice
        else
            match catalog with
            | CatalogImpl entries ->
                Ok (CatalogImpl (Map.add part (Bought price) entries))

    let assemble
        (part: PartNumber)
        (components: (PartNumber * int) list)
        (catalog: Catalog) :
        Result<Catalog, CatalogError> =
        if List.isEmpty components then
            Error NoComponents
        else
            let invalid =
                List.tryPick
                    (fun (component, quantity) ->
                        if quantity < 1 then Some component else None)
                    components
            match invalid with
            | Some component ->
                Error (InvalidQuantity component)
            | None ->
                match catalog with
                | CatalogImpl entries ->
                    let unknown =
                        List.tryPick
                            (fun (component, _) ->
                                if Map.containsKey component entries then None else Some component)
                            components
                    match unknown with
                    | Some component ->
                        Error (UnknownPart component)
                    | None ->
                        let normalized = normalize components
                        match findCycle part normalized entries with
                        | Some cycle ->
                            Error (Cycle cycle)
                        | None ->
                            let updated = Map.add part (Assembled normalized) entries
                            Ok (CatalogImpl updated)

    let cost (part: PartNumber) (catalog: Catalog) : decimal option =
        match catalog with
        | CatalogImpl entries ->
            let memo = Dictionary<PartNumber, decimal option>()

            let rec compute (current: PartNumber) : decimal option =
                match memo.TryGetValue(current) with
                | (true, value) -> value
                | _ ->
                    let value =
                        match Map.tryFind current entries with
                        | None ->
                            None
                        | Some (Bought price) ->
                            Some price
                        | Some (Assembled components) ->
                            let rec addComponents
                                (remaining: (PartNumber * int64) list)
                                (total: decimal) : decimal option =
                                match remaining with
                                | [] ->
                                    Some total
                                | (component, quantity) :: rest ->
                                    match compute component with
                                    | Some componentCost ->
                                        addComponents
                                            rest
                                            (total + ((decimal quantity) * componentCost))
                                    | None ->
                                        None
                            addComponents components 0m
                    memo.[current] <- value
                    value

            compute part
