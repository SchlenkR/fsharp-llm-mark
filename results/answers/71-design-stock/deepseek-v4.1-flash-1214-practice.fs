module Solution

open Given

type private Undo =
    | UndoReceive of Item * int
    | UndoReserve of Order * Item * int
    | UndoShip of Order * Map<Item, int>
    | UndoCancel of Order * Map<Item, int>

type Warehouse =
    private
        { Totals: Map<Item, int>
          Reservations: Map<Order, Map<Item, int>>
          History: Undo list }

module Warehouse =

    let private addTotal item quantity totals =
        let current = Map.tryFind item totals |> Option.defaultValue 0
        Map.add item (current + quantity) totals

    let private subtractTotal item quantity totals =
        let current = Map.tryFind item totals |> Option.defaultValue 0
        let remaining = current - quantity
        if remaining <= 0 then Map.remove item totals
        else Map.add item remaining totals

    let private addReservation order item quantity reservations =
        let items =
            Map.tryFind order reservations
            |> Option.defaultValue Map.empty
        let current = Map.tryFind item items |> Option.defaultValue 0
        let items = Map.add item (current + quantity) items
        Map.add order items reservations

    let private subtractReservation order item quantity reservations =
        match Map.tryFind order reservations with
        | None -> reservations
        | Some items ->
            let current = Map.tryFind item items |> Option.defaultValue 0
            let remaining = current - quantity
            let items =
                if remaining <= 0 then Map.remove item items
                else Map.add item remaining items
            if Map.isEmpty items then Map.remove order reservations
            else Map.add order items reservations

    let private reservedFor item reservations =
        reservations
        |> Map.fold (fun total _ items ->
            total + (Map.tryFind item items |> Option.defaultValue 0)) 0

    let private freeFor item warehouse =
        let total = Map.tryFind item warehouse.Totals |> Option.defaultValue 0
        total - reservedFor item warehouse.Reservations

    let empty : Warehouse =
        { Totals = Map.empty
          Reservations = Map.empty
          History = [] }

    let receive (quantity: int) (item: Item) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        if quantity < 1 then
            Error InvalidQuantity
        else
            Ok
                { warehouse with
                    Totals = addTotal item quantity warehouse.Totals
                    History = UndoReceive(item, quantity) :: warehouse.History }

    let reserve (order: Order) (quantity: int) (item: Item) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        if quantity < 1 then
            Error InvalidQuantity
        else
            let free = freeFor item warehouse
            if free < quantity then
                Error (NotEnough free)
            else
                Ok
                    { warehouse with
                        Reservations = addReservation order item quantity warehouse.Reservations
                        History = UndoReserve(order, item, quantity) :: warehouse.History }

    let ship (order: Order) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        match Map.tryFind order warehouse.Reservations with
        | None -> Error NothingReserved
        | Some items when Map.isEmpty items -> Error NothingReserved
        | Some items ->
            let totals =
                items
                |> Map.fold (fun totals item quantity ->
                    subtractTotal item quantity totals) warehouse.Totals
            Ok
                { warehouse with
                    Totals = totals
                    Reservations = Map.remove order warehouse.Reservations
                    History = UndoShip(order, items) :: warehouse.History }

    let cancel (order: Order) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        match Map.tryFind order warehouse.Reservations with
        | None -> Error NothingReserved
        | Some items when Map.isEmpty items -> Error NothingReserved
        | Some items ->
            Ok
                { warehouse with
                    Reservations = Map.remove order warehouse.Reservations
                    History = UndoCancel(order, items) :: warehouse.History }

    let undo (warehouse: Warehouse) : Result<Warehouse, Problem> =
        match warehouse.History with
        | [] -> Error NothingToUndo
        | UndoReceive(item, quantity) :: history ->
            Ok
                { warehouse with
                    Totals = subtractTotal item quantity warehouse.Totals
                    History = history }
        | UndoReserve(order, item, quantity) :: history ->
            Ok
                { warehouse with
                    Reservations = subtractReservation order item quantity warehouse.Reservations
                    History = history }
        | UndoShip(order, items) :: history ->
            let totals =
                items
                |> Map.fold (fun totals item quantity ->
                    addTotal item quantity totals) warehouse.Totals
            Ok
                { warehouse with
                    Totals = totals
                    Reservations = Map.add order items warehouse.Reservations
                    History = history }
        | UndoCancel(order, items) :: history ->
            Ok
                { warehouse with
                    Reservations = Map.add order items warehouse.Reservations
                    History = history }

    let stock (item: Item) (warehouse: Warehouse) : Stock =
        let total = Map.tryFind item warehouse.Totals |> Option.defaultValue 0
        let reserved = reservedFor item warehouse.Reservations
        { Total = total; Free = total - reserved }
