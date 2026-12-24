module Solution

open Given

type Catalog = private CatalogRep of Map<PartNumber, Choice<decimal, (PartNumber * int) list>>

module Catalog =

    let empty : Catalog = CatalogRep Map.empty

    let buy (price: decimal) (part: PartNumber) (CatalogRep parts) : Result<Catalog, CatalogError> =
        if price < 0m then Error NegativePrice
        else Ok (CatalogRep (Map.add part (Choice1Of2 price) parts))

    let assemble (components: (PartNumber * int) list) (part: PartNumber) (CatalogRep parts) : Result<Catalog, CatalogError> =
        if List.isEmpty components then Error NoComponents
        else
            match components |> List.tryFind (fun (_, quantity) -> quantity < 1) with
            | Some (component, _) -> Error (InvalidQuantity component)
            | None ->
                match components |> List.tryFind (fun (component, _) -> not (Map.containsKey component parts)) with
                | Some (component, _) -> Error (UnknownPart component)
                | None ->
                    let aggregated =
                        components
                        |> List.fold (fun (acc: Map<PartNumber, int>) (component, quantity) ->
                            let total = (Map.tryFind component acc |> Option.defaultValue 0) + quantity
                            Map.add component total acc) Map.empty
                        |> Map.toList

                    let memo = System.Collections.Generic.Dictionary<PartNumber, PartNumber list option>()

                    let rec pathToTarget (node: PartNumber) : PartNumber list option =
                        if node = part then Some []
                        else
                            match memo.TryGetValue node with
                            | true, cached -> cached
                            | _ ->
                                let result =
                                    match Map.tryFind node parts with
                                    | Some (Choice2Of2 children) ->
                                        children |> List.tryPick (fun (child, _) ->
                                            match pathToTarget child with
                                            | Some path -> Some (node :: path)
                                            | None -> None)
                                    | _ -> None
                                memo.[node] <- result
                                result

                    let rec check (remaining: (PartNumber * int) list) : Result<Catalog, CatalogError> =
                        match remaining with
                        | [] -> Ok (CatalogRep (Map.add part (Choice2Of2 aggregated) parts))
                        | (component, _) :: rest ->
                            match pathToTarget component with
                            | Some path -> Error (Cycle (part :: path))
                            | None -> check rest

                    check aggregated

    let cost (part: PartNumber) (CatalogRep parts) : decimal option =
        if not (Map.containsKey part parts) then None
        else
            let memo = System.Collections.Generic.Dictionary<PartNumber, decimal>()

            let rec compute (current: PartNumber) : decimal =
                match memo.TryGetValue current with
                | true, value -> value
                | _ ->
                    let value =
                        match Map.find current parts with
                        | Choice1Of2 price -> price
                        | Choice2Of2 components ->
                            components |> List.sumBy (fun (component, quantity) -> decimal quantity * compute component)
                    memo.[current] <- value
                    value

            Some (compute part)
