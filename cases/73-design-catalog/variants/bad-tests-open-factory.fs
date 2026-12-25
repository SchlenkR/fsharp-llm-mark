module Solution

open Given

type Entry =
    | Bought of price: decimal
    | Assembled of components: (PartNumber * int) list

type Catalog = private Catalog of Map<PartNumber, Entry>

module Catalog =
    let empty = Catalog Map.empty
    let ofMap entries = Catalog entries

    let private componentsOf part entries =
        match Map.tryFind part entries with
        | Some (Assembled components) -> List.map fst components
        | Some (Bought _)
        | None -> []

    /// The parts from start down to target, each containing the next.
    let private pathTo target entries start =
        let rec visit (path, seen) part =
            if Option.isSome path || Set.contains part seen then
                path, seen
            elif part = target then
                Some [part], seen
            else
                let rest, seen = componentsOf part entries |> List.fold visit (None, Set.add part seen)
                Option.map (fun rest -> part :: rest) rest, seen

        visit (None, Set.empty) start |> fst

    let buy part price (Catalog entries) =
        if price < 0m then
            Error NegativePrice
        else
            Ok (Catalog (Map.add part (Bought price) entries))

    let assemble part components (Catalog entries) =
        let badQuantity = components |> List.tryFind (fun (_, quantity) -> quantity < 1)
        let unknown = components |> List.tryFind (fun (it, _) -> not (Map.containsKey it entries))

        match components, badQuantity, unknown with
        | [], _, _ -> Error NoComponents
        | _, Some (it, _), _ -> Error (InvalidQuantity it)
        | _, None, Some (it, _) -> Error (UnknownPart it)
        | _, None, None ->
            match components |> List.tryPick (fst >> pathTo part entries) with
            | Some path -> Error (Cycle (part :: List.take (path.Length - 1) path))
            | None -> Ok (Catalog (Map.add part (Assembled components) entries))

    let cost part (Catalog entries) =
        let rec visit known part =
            if Map.containsKey part known then
                known
            else
                match Map.tryFind part entries with
                | None -> known
                | Some (Bought price) -> Map.add part price known
                | Some (Assembled components) ->
                    let known = List.fold visit known (List.map fst components)
                    let sum = components |> List.sumBy (fun (it, quantity) -> decimal quantity * known[it])
                    Map.add part sum known

        visit Map.empty part |> Map.tryFind part
