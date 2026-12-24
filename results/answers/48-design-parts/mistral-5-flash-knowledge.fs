module Solution

open Given

type private Entry =
    | Bought of decimal
    | Assembled of (PartNumber * int) list

type Catalog = private {
    Entries: Map<PartNumber, Entry>
}

module Catalog =

    let empty: Catalog = {
        Entries = Map.empty
    }

    let buy (price: decimal) (part: PartNumber) (catalog: Catalog)
        : Result<Catalog, CatalogError> =
        if price < 0m then
            Error NegativePrice
        else
            Ok {
                Entries = Map.add part (Bought price) catalog.Entries
            }

    let assemble (components: (PartNumber * int) list) (part: PartNumber)
        (catalog: Catalog) : Result<Catalog, CatalogError> =
        if List.isEmpty components then
            Error NoComponents
        else
            match List.tryFind (fun (_, quantity) -> quantity < 1) components with
            | Some (component, _) -> Error (InvalidQuantity component)
            | None ->
                match
                    List.tryFind
                        (fun (component, _) ->
                            not (Map.containsKey component catalog.Entries))
                        components
                with
                | Some (component, _) -> Error (UnknownPart component)
                | None ->
                    let quantities =
                        components
                        |> List.fold
                            (fun acc (component, quantity) ->
                                match Map.tryFind component acc with
                                | Some existing ->
                                    Map.add component (existing + quantity) acc
                                | None ->
                                    Map.add component quantity acc)
                            Map.empty

                    let normalized = Map.toList quantities
                    let memo =
                        System.Collections.Generic.Dictionary<
                            PartNumber,
                            PartNumber list option
                         >()

                    let rec pathToTarget node =
                        match memo.TryGetValue node with
                        | true, path -> path
                        | false, _ ->
                            let path =
                                if node = part then
                                    Some []
                                else
                                    match Map.tryFind node catalog.Entries with
                                    | Some (Assembled dependencies) ->
                                        dependencies
                                        |> List.tryPick
                                            (fun (dependency, _) ->
                                                match pathToTarget dependency with
                                                | Some rest -> Some (node :: rest)
                                                | None -> None)
                                    | _ -> None

                            memo.Add(node, path)
                            path

                    let cycle =
                        normalized
                        |> List.tryPick
                            (fun (component, _) ->
                                match pathToTarget component with
                                | Some path -> Some (part :: path)
                                | None -> None)

                    match cycle with
                    | Some path -> Error (Cycle path)
                    | None ->
                        Ok {
                            Entries =
                                Map.add part (Assembled normalized) catalog.Entries
                        }

    let cost (part: PartNumber) (catalog: Catalog) : decimal option =
        let cache =
            System.Collections.Generic.Dictionary<PartNumber, decimal>()

        let rec evaluate node =
            match cache.TryGetValue node with
            | true, value -> Some value
            | false, _ ->
                match Map.tryFind node catalog.Entries with
                | None -> None
                | Some (Bought price) ->
                    cache.Add(node, price)
                    Some price
                | Some (Assembled components) ->
                    let total =
                        components
                        |> List.fold
                            (fun acc (component, quantity) ->
                                match acc with
                                | None -> None
                                | Some sum ->
                                    match evaluate component with
                                    | Some componentCost ->
                                        Some (
                                            sum + decimal quantity * componentCost
                                        )
                                    | None -> None)
                            (Some 0m)

                    match total with
                    | Some value -> cache.Add(node, value)
                    | None -> ()

                    total

        evaluate part
