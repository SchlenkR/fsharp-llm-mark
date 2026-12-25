module Solution

open Given

// The whole state of the warehouse, plus a link to the state right before
// the most recent change, so undo can walk back through history.
type Warehouse =
    { Pieces: Map<Item, int>
      Reserved: Map<Order * Item, int>
      Before: Warehouse option }

module Warehouse =

    let empty: Warehouse =
        { Pieces = Map.empty
          Reserved = Map.empty
          Before = None }

    let private freePieces (item: Item) (warehouse: Warehouse) =
        let received =
            warehouse.Pieces |> Map.tryFind item |> Option.defaultValue 0

        let reserved =
            warehouse.Reserved
            |> Seq.sumBy (fun ((_, reservedItem), pieces) ->
                if reservedItem = item then pieces else 0)

        received - reserved

    let receive (quantity: int) (item: Item) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        if quantity < 1 then
            Error InvalidQuantity
        else
            let pieces =
                warehouse.Pieces
                |> Map.change item (function
                    | Some count -> Some (count + quantity)
                    | None -> Some quantity)

            Ok { warehouse with Pieces = pieces; Before = Some warehouse }

    let reserve (order: Order) (quantity: int) (item: Item) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        if quantity < 1 then
            Error InvalidQuantity
        else
            let free = freePieces item warehouse

            if quantity > free then
                Error (NotEnough free)
            else
                let reserved =
                    warehouse.Reserved
                    |> Map.change (order, item) (function
                        | Some count -> Some (count + quantity)
                        | None -> Some quantity)

                Ok { warehouse with Reserved = reserved; Before = Some warehouse }

    let ship (order: Order) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        let reservations =
            warehouse.Reserved
            |> Map.toList
            |> List.filter (fun ((reservedOrder, _), _) -> reservedOrder = order)

        match reservations with
        | [] ->
            Error NothingReserved
        | reservations ->
            let pieces =
                reservations
                |> List.fold
                    (fun pieces ((_, item), count) ->
                        Map.change item
                            (function
                                | Some left -> Some (left - count)
                                | None -> Some 0)
                            pieces)
                    warehouse.Pieces

            let remaining =
                reservations
                |> List.fold (fun reserved (key, _) -> Map.remove key reserved) warehouse.Reserved

            Ok { warehouse with Pieces = pieces; Reserved = remaining; Before = Some warehouse }

    let cancel (order: Order) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        let reservations =
            warehouse.Reserved
            |> Map.toList
            |> List.filter (fun ((reservedOrder, _), _) -> reservedOrder = order)

        match reservations with
        | [] ->
            Error NothingReserved
        | reservations ->
            let remaining =
                reservations
                |> List.fold (fun reserved (key, _) -> Map.remove key reserved) warehouse.Reserved

            Ok { warehouse with Reserved = remaining; Before = Some warehouse }

    let undo (warehouse: Warehouse) : Result<Warehouse, Problem> =
        match warehouse.Before with
        | Some previous -> Ok previous
        | None -> Error NothingToUndo

    let stock (item: Item) (warehouse: Warehouse) : Stock =
        let total =
            warehouse.Pieces |> Map.tryFind item |> Option.defaultValue 0

        { Stock.Total = total
          Stock.Free = freePieces item warehouse }
