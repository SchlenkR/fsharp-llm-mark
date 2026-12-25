module Solution

open Given

type private Operation =
    | Received of Item * int
    | Reserved of Order * Item * int
    | Shipped of Order
    | Cancelled of Order

type Warehouse = private { Operations: Operation list }

module Warehouse =
    let empty : Warehouse = { Operations = [] }

    let private addToMap key amount map =
        let current = map |> Map.tryFind key |> Option.defaultValue 0
        map |> Map.add key (current + amount)

    let private addReservation
        (order: Order)
        (item: Item)
        (quantity: int)
        (reservations: Map<Order, Map<Item, int>>)
        =
        let orderReservations =
            reservations
            |> Map.tryFind order
            |> Option.defaultValue Map.empty
            |> addToMap item quantity

        reservations |> Map.add order orderReservations

    let private removeReservation
        (order: Order)
        (reservations: Map<Order, Map<Item, int>>)
        =
        reservations |> Map.remove order

    let private applyOperation
        (operation: Operation)
        (state: Map<Item, int> * Map<Order, Map<Item, int>>)
        =
        let total, reservations = state

        match operation with
        | Received (item, quantity) ->
            addToMap item quantity total, reservations
        | Reserved (order, item, quantity) ->
            total, addReservation order item quantity reservations
        | Shipped order ->
            match Map.tryFind order reservations with
            | None -> total, reservations
            | Some orderReservations ->
                let total' =
                    orderReservations
                    |> Map.fold (fun acc item quantity -> addToMap item (-quantity) acc) total

                total', removeReservation order reservations
        | Cancelled order ->
            total, removeReservation order reservations

    let private stateOf (warehouse: Warehouse) =
        warehouse.Operations
        |> List.rev
        |> List.fold (fun state operation -> applyOperation operation state) (Map.empty, Map.empty)

    let private reservedFor
        (item: Item)
        (reservations: Map<Order, Map<Item, int>>)
        =
        reservations
        |> Map.fold
            (fun acc _ orderReservations ->
                acc
                + (orderReservations
                   |> Map.tryFind item
                   |> Option.defaultValue 0))
            0

    let private freeFor
        (item: Item)
        (total: Map<Item, int>)
        (reservations: Map<Order, Map<Item, int>>)
        =
        let totalQuantity = total |> Map.tryFind item |> Option.defaultValue 0
        totalQuantity - reservedFor item reservations

    let receive
        (quantity: int)
        (item: Item)
        (warehouse: Warehouse)
        : Result<Warehouse, Problem>
        =
        if quantity < 1 then
            Error InvalidQuantity
        else
            Ok { warehouse with Operations = Received (item, quantity) :: warehouse.Operations }

    let reserve
        (order: Order)
        (quantity: int)
        (item: Item)
        (warehouse: Warehouse)
        : Result<Warehouse, Problem>
        =
        if quantity < 1 then
            Error InvalidQuantity
        else
            let total, reservations = stateOf warehouse
            let free = freeFor item total reservations

            if free < quantity then
                Error (NotEnough free)
            else
                Ok { warehouse with Operations = Reserved (order, item, quantity) :: warehouse.Operations }

    let ship (order: Order) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        let _, reservations = stateOf warehouse

        match Map.tryFind order reservations with
        | Some orderReservations when not (Map.isEmpty orderReservations) ->
            Ok { warehouse with Operations = Shipped order :: warehouse.Operations }
        | _ ->
            Error NothingReserved

    let cancel (order: Order) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        let _, reservations = stateOf warehouse

        match Map.tryFind order reservations with
        | Some orderReservations when not (Map.isEmpty orderReservations) ->
            Ok { warehouse with Operations = Cancelled order :: warehouse.Operations }
        | _ ->
            Error NothingReserved

    let undo (warehouse: Warehouse) : Result<Warehouse, Problem> =
        match warehouse.Operations with
        | [] -> Error NothingToUndo
        | _ :: rest -> Ok { warehouse with Operations = rest }

    let stock (item: Item) (warehouse: Warehouse) : Stock =
        let total, reservations = stateOf warehouse
        let totalQuantity = total |> Map.tryFind item |> Option.defaultValue 0
        let free = totalQuantity - reservedFor item reservations
        { Total = totalQuantity; Free = free }
