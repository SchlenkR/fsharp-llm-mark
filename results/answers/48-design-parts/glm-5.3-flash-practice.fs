module Solution

open Given

type private Entry =
    | Bought of decimal
    | Assembled of (PartNumber * int) list

type Catalog =
    private { parts: Map<PartNumber, Entry> }

[<RequireQualifiedAccess>]
module Catalog =

    let empty: Catalog = { parts = Map.empty }

    let cost (part: PartNumber) (catalog: Catalog) : decimal option =
        match Map.tryFind part catalog.parts with
        | None -> None
        | Some _ ->
            let memo = System.Collections.Generic.Dictionary<PartNumber, decimal>()
            let rec calc p =
                match memo.TryGetValue p with
                | true, v -> v
                | false, _ ->
                    let v =
                        match Map.find p catalog.parts with
                        | Bought price -> price
                        | Assembled components ->
                            components
                            |> List.sumBy (fun (c, q) -> decimal q * calc c)
                    memo[p] <- v
                    v
            Some (calc part)

    let buy (price: decimal) (part: PartNumber) (catalog: Catalog) : Result<Catalog, CatalogError> =
        if price < 0m then
            Error NegativePrice
        else
            Ok { parts = Map.add part (Bought price) catalog.parts }

    let assemble
        (components: (PartNumber * int) list)
        (part: PartNumber)
        (catalog: Catalog)
        : Result<Catalog, CatalogError> =

        if List.isEmpty components then
            Error NoComponents
        else
            let invalid =
                components
                |> List.tryFind (fun (_, q) -> q < 1)
                |> Option.map (fun (p, _) -> InvalidQuantity p)

            match invalid with
            | Some e -> Error e
            | None ->
                let unknown =
                    components
                    |> List.tryFind (fun (p, _) -> not (Map.containsKey p catalog.parts))
                    |> Option.map (fun (p, _) -> UnknownPart p)

                match unknown with
                | Some e -> Error e
                | None ->
                    // Search for a cycle reachable from the part being entered.
                    let rec visit path (onPath: Set<PartNumber>) (done_: Set<PartNumber>) p =
                        if Set.contains p onPath then
                            // p occurs in path; the cycle is the segment from p onward.
                            let rec segment acc = function
                                | [] -> acc
                                | x :: rest ->
                                    if x = p then x :: acc
                                    else segment (x :: acc) rest
                            Some (Cycle (segment [] path))
                        elif Set.contains p done_ then
                            None
                        else
                            let components =
                                match Map.tryFind p catalog.parts with
                                | Some (Assembled cs) -> cs
                                | _ -> []
                            let onPath' = Set.add p onPath
                            let rec loop ds cs =
                                match cs with
                                | [] -> None
                                | (c, _) :: rest ->
                                    match visit (p :: path) onPath' ds c with
                                    | Some e -> Some e
                                    | None -> loop (Set.add c ds) rest
                            loop done_ components

                    match visit [] Set.empty Set.empty part with
                    | Some e -> Error e
                    | None ->
                        let merged =
                            components
                            |> List.fold
                                (fun acc (p, q) ->
                                    let existing = acc |> Map.tryFind p |> Option.defaultValue 0
                                    Map.add p (existing + q) acc)
                                Map.empty
                            |> Map.toList
                            |> List.map (fun (p, q) -> p, q)
                        Ok { parts = Map.add part (Assembled merged) catalog.parts }
