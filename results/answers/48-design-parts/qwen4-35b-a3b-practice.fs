module Solution

open Given
open System.Collections.Generic

type Entry =
    | Bought of decimal
    | Assembled of (PartNumber * int) list

type Catalog internal (parts: Map<PartNumber, Entry>) =
    member _.Parts = parts

module Catalog =
    let empty = Catalog(Map.empty)

    let private tryEntry (part: PartNumber) (catalog: Catalog) =
        catalog.Parts |> Map.tryFind part

    let buy (price: decimal) (part: PartNumber) (catalog: Catalog) : Result<Catalog, CatalogError> =
        if price < 0m then Error NegativePrice
        else Ok(Catalog(catalog.Parts |> Map.add part (Bought price)))

    let private mergeQuantities (components: (PartNumber * int) list) : Map<PartNumber, int> =
        components
        |> List.fold
            (fun acc (part, quantity) ->
                Map.add part (quantity + (acc |> Map.tryFind part |> Option.defaultValue 0)) acc)
            Map.empty

    // Depth-first search over the new components and the existing catalog;
    // returns the cycle [start; ...; current] when some component chain leads
    // back to `start`. Each part is expanded at most once, so shared
    // sub-assemblies are not followed repeatedly.
    let private findCycle (start: PartNumber) (components: (PartNumber * int) list) (catalog: Catalog) : PartNumber list option =
        let visited = HashSet<PartNumber>()
        let rec dfs (current: PartNumber) (path: PartNumber list) : PartNumber list option =
            visited.Add(current) |> ignore
            match tryEntry current catalog with
            | Some(Assembled comps) ->
                comps
                |> List.tryPick (fun (comp, _) ->
                    if comp = start then Some(start :: List.rev path)
                    elif not (visited.Contains(comp)) then dfs comp (comp :: path)
                    else None)
            | _ -> None
        components
        |> List.tryPick (fun (comp, _) ->
            if comp = start then Some [ start ]
            elif not (visited.Contains(comp)) then dfs comp [ comp ]
            else None)

    let assemble (components: (PartNumber * int) list) (part: PartNumber) (catalog: Catalog) : Result<Catalog, CatalogError> =
        match components with
        | [] -> Error NoComponents
        | _ ->
            match components |> List.tryFind (fun (_, quantity) -> quantity < 1) with
            | Some(comp, _) -> Error(InvalidQuantity comp)
            | None ->
                match components |> List.tryFind (fun (comp, _) -> catalog.Parts |> Map.containsKey comp |> not) with
                | Some(comp, _) -> Error(UnknownPart comp)
                | None ->
                    match findCycle part components catalog with
                    | Some cycle -> Error(Cycle cycle)
                    | None ->
                        Ok(Catalog(catalog.Parts |> Map.add part (Assembled(mergeQuantities components |> Map.toList))))

    // Recursive cost with a memo, so shared sub-assemblies are priced once.
    let rec private costRec (part: PartNumber) (catalog: Catalog) (memo: Dictionary<PartNumber, decimal>) : decimal option =
        match tryEntry part catalog with
        | Some(Bought price) -> Some price
        | Some(Assembled components) ->
            match memo.TryGetValue(part) with
            | (true, total) -> Some total
            | _ ->
                let mutable total = 0m
                let mutable found = true
                for (comp, quantity) in components do
                    match costRec comp catalog memo with
                    | Some cost -> total <- total + decimal quantity * cost
                    | None -> found <- false
                if found then
                    memo.[part] <- total
                    Some total
                else
                    None
        | None -> None

    let cost (part: PartNumber) (catalog: Catalog) : decimal option =
        costRec part catalog (Dictionary<PartNumber, decimal>())
