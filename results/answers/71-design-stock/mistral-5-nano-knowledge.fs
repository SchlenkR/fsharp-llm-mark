module Solution

open Given

type Warehouse = private
    | NoOperations
    | ReceiveOperation of int * Item * Warehouse
    | ReserveOperation of Order * int * Item * Warehouse
    | ShipOperation of Order * Warehouse
    | CancelOperation of Order * Warehouse

module Warehouse =
    open Given

    let private addTotal (item: Item) (quantity: int) (totals: Map<Item, int>) : Map<Item, int> =
        let current = Map.tryFind item totals |> Option.defaultValue 0
        Map.add item (current + quantity) totals

    let private subtractTotal (item: Item) (quantity: int) (totals: Map<Item, int>) : Map<Item, int> =
        let current = Map.tryFind item totals |> Option.defaultValue 0
        let remaining = current - quantity
        if remaining = 0 then Map.remove item totals
        else Map.add item remaining totals

    let private addReservation (order: Order) (item: Item) (quantity: int)
        (reservations: Map<Order, Map<Item, int>>) : Map<Order, Map<Item, int>> =
        let forOrder : Map<Item, int> =
            Map.tryFind order reservations
            |> Option.defaultValue Map.empty
        let current = Map.tryFind item forOrder |> Option.defaultValue 0
        let updated = Map.add item (current + quantity) forOrder
        Map.add order updated reservations

    let private reservedFor (item: Item) (reservations: Map<Order, Map<Item, int>>) : int =
        reservations
        |> Map.toList
        |> List.fold (fun sum (_, forOrder) ->
            sum + (Map.tryFind item forOrder |> Option.defaultValue 0)) 0

    let private replay (warehouse: Warehouse) : Map<Item, int> * Map<Order, Map<Item, int>> =
        let rec collect (operations: Warehouse list) (current: Warehouse) : Warehouse list =
            match current with
            | NoOperations -> operations
            | ReceiveOperation(_, _, previous) as node ->
                collect (node :: operations) previous
            | ReserveOperation(_, _, _, previous) as node ->
                collect (node :: operations) previous
            | ShipOperation(_, previous) as node ->
                collect (node :: operations) previous
            | CancelOperation(_, previous) as node ->
                collect (node :: operations) previous

        let initialTotals : Map<Item, int> = Map.empty
        let initialReservations : Map<Order, Map<Item, int>> = Map.empty
        let operations = collect [] warehouse

        operations
        |> List.fold (fun (totals, reservations) operation ->
            match operation with
            | ReceiveOperation(quantity, item, _) ->
                addTotal item quantity totals, reservations
            | ReserveOperation(order, quantity, item, _) ->
                totals, addReservation order item quantity reservations
            | ShipOperation(order, _) ->
                match Map.tryFind order reservations with
                | Some reserved ->
                    let newTotals =
                        reserved
                        |> Map.toList
                        |> List.fold (fun currentTotals (item, quantity) ->
                            subtractTotal item quantity currentTotals) totals
                    newTotals, Map.remove order reservations
                | None -> totals, reservations
            | CancelOperation(order, _) ->
                totals, Map.remove order reservations
            | NoOperations -> totals, reservations) (initialTotals, initialReservations)

    let empty : Warehouse =
        NoOperations

    let receive (quantity: int) (item: Item) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        if quantity < 1 then Error InvalidQuantity
        else Ok (ReceiveOperation(quantity, item, warehouse))

    let reserve (order: Order) (quantity: int) (item: Item) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        if quantity < 1 then Error InvalidQuantity
        else
            let totals, reservations = replay warehouse
            let total = Map.tryFind item totals |> Option.defaultValue 0
            let free = total - reservedFor item reservations
            if free < quantity then Error (NotEnough free)
            else Ok (ReserveOperation(order, quantity, item, warehouse))

    let ship (order: Order) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        let _, reservations = replay warehouse
        match Map.tryFind order reservations with
        | Some reserved when not (Map.isEmpty reserved) ->
            Ok (ShipOperation(order, warehouse))
        | _ -> Error NothingReserved

    let cancel (order: Order) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        let _, reservations = replay warehouse
        match Map.tryFind order reservations with
        | Some reserved when not (Map.isEmpty reserved) ->
            Ok (CancelOperation(order, warehouse))
        | _ -> Error NothingReserved

    let undo (warehouse: Warehouse) : Result<Warehouse, Problem> =
        match warehouse with
        | NoOperations -> Error NothingToUndo
        | ReceiveOperation(_, _, previous) -> Ok previous
        | ReserveOperation(_, _, _, previous) -> Ok previous
        | ShipOperation(_, previous) -> Ok previous
        | CancelOperation(_, previous) -> Ok previous

    let stock (item: Item) (warehouse: Warehouse) : Stock =
        let totals, reservations = replay warehouse
        let total = Map.tryFind item totals |> Option.defaultValue 0
        { Total = total
          Free = total - reservedFor item reservations }
