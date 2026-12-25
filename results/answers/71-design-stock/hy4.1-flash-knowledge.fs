module Solution

open Given

type private UndoAction =
    | UndoReceive of int * Item
    | UndoReserve of Order * int * Item
    | UndoShip of Order * Map<Item, int>
    | UndoCancel of Order * Map<Item, int>

type Warehouse = private
    { FreePieces: Map<Item, int>
      Reservations: Map<Order, Map<Item, int>>
      UndoStack: UndoAction list }

module Warehouse =

    let empty: Warehouse =
        { FreePieces = Map.empty
          Reservations = Map.empty
          UndoStack = [] }

    let private addQuantity item quantity (pieces: Map<Item, int>) =
        if quantity = 0 then
            pieces
        else
            let current =
                match pieces |> Map.tryFind item with
                | Some amount -> amount
                | None -> 0
            pieces |> Map.add item (current + quantity)

    let private subtractQuantity item quantity (pieces: Map<Item, int>) =
        let current =
            match pieces |> Map.tryFind item with
            | Some amount -> amount
            | None -> 0
        let remaining = current - quantity
        if remaining <= 0 then
            pieces |> Map.remove item
        else
            pieces |> Map.add item remaining

    let private addReservation order item quantity (reservations: Map<Order, Map<Item, int>>) =
        let byItem: Map<Item, int> =
            match reservations |> Map.tryFind order with
            | Some items -> items
            | None -> Map.empty
        let byItem' = addQuantity item quantity byItem
        reservations |> Map.add order byItem'

    let private subtractReservation order item quantity (reservations: Map<Order, Map<Item, int>>) =
        match reservations |> Map.tryFind order with
        | None -> reservations
        | Some byItem ->
            let byItem' = subtractQuantity item quantity byItem
            if Map.isEmpty byItem' then
                reservations |> Map.remove order
            else
                reservations |> Map.add order byItem'

    let private reservationsFor order (reservations: Map<Order, Map<Item, int>>) =
        match reservations |> Map.tryFind order with
        | Some byItem when not (Map.isEmpty byItem) -> Some byItem
        | _ -> None

    let receive quantity item (warehouse: Warehouse) : Result<Warehouse, Problem> =
        if quantity < 1 then
            Error InvalidQuantity
        else
            let freePieces' = addQuantity item quantity warehouse.FreePieces
            let next =
                { warehouse with
                    FreePieces = freePieces'
                    UndoStack = UndoReceive(quantity, item) :: warehouse.UndoStack }
            Ok next

    let reserve order quantity item (warehouse: Warehouse) : Result<Warehouse, Problem> =
        if quantity < 1 then
            Error InvalidQuantity
        else
            let free =
                match warehouse.FreePieces |> Map.tryFind item with
                | Some amount -> amount
                | None -> 0
            if free < quantity then
                Error (NotEnough free)
            else
                let freePieces' = subtractQuantity item quantity warehouse.FreePieces
                let reservations' = addReservation order item quantity warehouse.Reservations
                let next =
                    { warehouse with
                        FreePieces = freePieces'
                        Reservations = reservations'
                        UndoStack = UndoReserve(order, quantity, item) :: warehouse.UndoStack }
                Ok next

    let ship order (warehouse: Warehouse) : Result<Warehouse, Problem> =
        match reservationsFor order warehouse.Reservations with
        | None -> Error NothingReserved
        | Some removed ->
            let reservations' = warehouse.Reservations |> Map.remove order
            let next =
                { warehouse with
                    Reservations = reservations'
                    UndoStack = UndoShip(order, removed) :: warehouse.UndoStack }
            Ok next

    let cancel order (warehouse: Warehouse) : Result<Warehouse, Problem> =
        match reservationsFor order warehouse.Reservations with
        | None -> Error NothingReserved
        | Some removed ->
            let freePieces' =
                removed
                |> Map.fold
                    (fun acc item quantity -> addQuantity item quantity acc)
                    warehouse.FreePieces
            let reservations' = warehouse.Reservations |> Map.remove order
            let next =
                { warehouse with
                    FreePieces = freePieces'
                    Reservations = reservations'
                    UndoStack = UndoCancel(order, removed) :: warehouse.UndoStack }
            Ok next

    let undo (warehouse: Warehouse) : Result<Warehouse, Problem> =
        match warehouse.UndoStack with
        | [] -> Error NothingToUndo
        | action :: remaining ->
            let next =
                match action with
                | UndoReceive(quantity, item) ->
                    { warehouse with
                        FreePieces = subtractQuantity item quantity warehouse.FreePieces
                        UndoStack = remaining }
                | UndoReserve(order, quantity, item) ->
                    { warehouse with
                        FreePieces = addQuantity item quantity warehouse.FreePieces
                        Reservations = subtractReservation order quantity item warehouse.Reservations
                        UndoStack = remaining }
                | UndoShip(order, removed) ->
                    { warehouse with
                        Reservations = Map.add order removed warehouse.Reservations
                        UndoStack = remaining }
                | UndoCancel(order, removed) ->
                    let freePieces' =
                        removed
                        |> Map.fold
                            (fun acc item quantity -> subtractQuantity item quantity acc)
                            warehouse.FreePieces
                    { warehouse with
                        FreePieces = freePieces'
                        Reservations = Map.add order removed warehouse.Reservations
                        UndoStack = remaining }
            Ok next

    let stock item (warehouse: Warehouse) : Stock =
        let free =
            match warehouse.FreePieces |> Map.tryFind item with
            | Some amount -> amount
            | None -> 0
        let reservedTotal =
            warehouse.Reservations
            |> Map.fold
                (fun total _ byItem ->
                    match byItem |> Map.tryFind item with
                    | Some amount -> total + amount
                    | None -> total)
                0
        { Total = free + reservedTotal; Free = free }
