module Solution

open Given
open System.Collections.Generic

type Entry =
    | Bought of decimal
    | Assembled of (PartNumber * int) list

type Catalog =
    { entries: Map<PartNumber, Entry> }

module Catalog =
    let empty : Catalog = { entries = Map.empty }

    let buy (price: decimal) (part: PartNumber) (catalog: Catalog) : Result<Catalog, CatalogError> =
        if price < 0m then Error NegativePrice
        else Ok { catalog with entries = catalog.entries.Add(part, Bought price) }

    let rec findCycle (entries: Map<PartNumber, Entry>) (target: PartNumber) : Result<unit, CatalogError> =
        let visited = HashSet<PartNumber>()
        let rec dfs node path =
            if node = target then Some (target :: path)
            elif visited.Contains node then None
            else
                visited.Add node |> ignore
                match Map.tryFind node entries with
                | Some (Assembled comps) ->
                    comps
                    |> List.tryPick (fun (c, _) -> dfs c (node :: path))
                | _ -> None
        match Map.tryFind target entries with
        | None -> Ok ()
        | Some entry ->
            let comps =
                match entry with
                | Assembled c -> c
                | Bought _ -> []
            match comps |> List.tryPick (fun (c, _) -> dfs c []) with
            | Some cycle -> Error (Cycle cycle)
            | None -> Ok ()

    let assemble (components: (PartNumber * int) list) (part: PartNumber) (catalog: Catalog) : Result<Catalog, CatalogError> =
        match components with
        | [] -> Error NoComponents
        | _ ->
            let merged =
                (Map.empty, components)
                ||> List.fold (fun acc (p, q) -> acc |> Map.change p (function Some old -> Some (old + q) | None -> Some q))
                |> Map.toList
            let invalid = merged |> List.tryFind (fun (_, q) -> q < 1)
            match invalid with
            | Some (p, _) -> Error (InvalidQuantity p)
            | None ->
                let unknown =
                    merged
                    |> List.tryPick (fun (p, _) ->
                        match Map.tryFind p catalog.entries with
                        | Some _ -> None
                        | None -> Some p)
                match unknown with
                | Some p -> Error (UnknownPart p)
                | None ->
                    let candidate = { catalog with entries = catalog.entries.Add(part, Assembled merged) }
                    match findCycle candidate.entries part with
                    | Error e -> Error e
                    | Ok () -> Ok candidate

    let cost (part: PartNumber) (catalog: Catalog) : decimal option =
        let memo = Dictionary<PartNumber, decimal option>()
        let rec go node =
            match memo.TryGetValue node with
            | true, v -> v
            | false, _ ->
                let v =
                    match Map.tryFind node catalog.entries with
                    | None -> None
                    | Some (Bought price) -> Some price
                    | Some (Assembled comps) ->
                        comps
                        |> List.fold (fun acc (c, q) ->
                            match acc with
                            | None -> None
                            | Some total ->
                                match go c with
                                | Some cc -> Some (total + decimal q * cc)
                                | None -> None) (Some 0m)
                memo.[node] <- v
                v
        go part
