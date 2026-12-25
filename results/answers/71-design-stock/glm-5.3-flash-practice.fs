module Solution

open Given

/// A change made to a warehouse, kept so that it can be taken back again.
type private Change =
    | Received of Item * int
    | Reserved of Order * Item * int
    | Shipped of Order * (Item * int) list
    | Cancelled of Order * (Item * int) list

/// The pieces in a warehouse and the pieces set aside for orders.
type Warehouse =
    private
        { Total: Map<Item, int>
          SetAside: Map<Order, Map<Item, int>>
          History: Change list }

/// A warehouse that sets goods aside for orders.
[<RequireQualifiedAccess>]
module Warehouse =

    /// A warehouse without pieces and without reservations.
    let empty: Warehouse =
        { Total = Map.empty
          SetAside = Map.empty
          History = [] }

    /// Adds pieces of an item to the stock.
    let receive (quantity: int) (item: Item) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        if quantity < 1 then
            Error InvalidQuantity
        else
            let total = warehouse.Total |> Map.tryFind item |> Option.defaultValue 0
            Ok
                { warehouse with
                    Total = warehouse.Total |> Map.add item (total + quantity)
                    History = Received(item, quantity) :: warehouse.History }

    /// Pieces of an item that no order has set aside.
    let private freeOf (item: Item) (warehouse: Warehouse) : int =
        let total = warehouse.Total |> Map.tryFind item |> Option.defaultValue 0
        let setAside =
            warehouse.SetAside
            |> Map.fold (fun sum _ items -> sum + (items |> Map.tryFind item |> Option.defaultValue 0)) 0
        total - setAside

    /// Sets free pieces of an item aside for an order.
    let reserve (order: Order) (quantity: int) (item: Item) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        if quantity < 1 then
            Error InvalidQuantity
        else
            let free = freeOf item warehouse
            if free < quantity then
                Error(NotEnough free)
            else
                let items = warehouse.SetAside |> Map.tryFind order |> Option.defaultValue Map.empty
                let already = items |> Map.tryFind item |> Option.defaultValue 0
                Ok
                    { warehouse with
                        SetAside = warehouse.SetAside |> Map.add order (items |> Map.add item (already + quantity))
                        History = Reserved(order, item, quantity) :: warehouse.History }

    /// Removes all pieces set aside for an order from the stock.
    let ship (order: Order) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        match warehouse.SetAside |> Map.tryFind order with
        | None ->
            Error NothingReserved
        | Some items ->
            let total =
                (warehouse.Total, items)
                ||> Map.fold (fun total item quantity ->
                    let left = total |> Map.tryFind item |> Option.defaultValue 0
                    total |> Map.add item (left - quantity))
            Ok
                { Total = total
                  SetAside = warehouse.SetAside |> Map.remove order
                  History = Shipped(order, items |> Map.toList) :: warehouse.History }

    /// Sets all pieces that were set aside for an order free again.
    let cancel (order: Order) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        match warehouse.SetAside |> Map.tryFind order with
        | None ->
            Error NothingReserved
        | Some items ->
            Ok
                { warehouse with
                    SetAside = warehouse.SetAside |> Map.remove order
                    History = Cancelled(order, items |> Map.toList) :: warehouse.History }

    /// Takes back the latest receive, reserve, ship or cancel that has not been taken back yet.
    let undo (warehouse: Warehouse) : Result<Warehouse, Problem> =
        match warehouse.History with
        | [] ->
            Error NothingToUndo
        | change :: rest ->
            let total, setAside =
                match change with
                | Received(item, quantity) ->
                    let left = warehouse.Total |> Map.tryFind item |> Option.defaultValue 0
                    let left = left - quantity
                    let total =
                        if left = 0 then warehouse.Total |> Map.remove item
                        else warehouse.Total |> Map.add item left
                    (total, warehouse.SetAside)
                | Reserved(order, item, quantity) ->
                    let items = warehouse.SetAside |> Map.find order
                    let already = items |> Map.find item
                    let already = already - quantity
                    let items =
                        if already = 0 then items |> Map.remove item
                        else items |> Map.add item already
                    let setAside =
                        if Map.isEmpty items then warehouse.SetAside |> Map.remove order
                        else warehouse.SetAside |> Map.add order items
                    (warehouse.Total, setAside)
                | Shipped(order, items) ->
                    let total =
                        (warehouse.Total, items)
                        ||> List.fold (fun total (item, quantity) ->
                            let left = total |> Map.tryFind item |> Option.defaultValue 0
                            total |> Map.add item (left + quantity))
                    (total, warehouse.SetAside |> Map.add order (items |> Map.ofList))
                | Cancelled(order, items) ->
                    (warehouse.Total, warehouse.SetAside |> Map.add order (items |> Map.ofList))
            Ok
                { Total = total
                  SetAside = setAside
                  History = rest }

    /// How many pieces of an item the warehouse holds in total and how many of them are free.
    let stock (item: Item) (warehouse: Warehouse) : Stock =
        let total = warehouse.Total |> Map.tryFind item |> Option.defaultValue 0
        { Total = total; Free = freeOf item warehouse }
