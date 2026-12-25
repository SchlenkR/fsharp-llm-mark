module Solution

open Given

type private Operation =
    | Received of int * Item
    | Reserved of Order * int * Item
    | Shipped of Order
    | Cancelled of Order

type Warehouse = private { History: Operation list }

module Warehouse =
    type private State =
        { Totals: Map<Item, int>
          Reservations: Map<Order, Map<Item, int>> }

    let private emptyState =
        { Totals = Map.empty
          Reservations = Map.empty }

    let private addTotal item quantity totals =
        Map.change item (fun current ->
            match current with
            | Some total -> Some (total + quantity)
            | None -> Some quantity) totals

    let private subtractTotal item quantity totals =
        Map.change item (fun current ->
            match current with
            | Some total -> Some (total - quantity)
            | None -> None) totals

    let private reservedForItem item reservations =
        Map.fold (fun reserved _ orderReservations ->
            let quantity =
                Map.tryFind item orderReservations
                |> Option.defaultValue 0
            reserved + quantity) 0 reservations

    let private apply operation state =
        match operation with
        | Received(quantity, item) ->
            { state with Totals = addTotal item quantity state.Totals }
        | Reserved(order, quantity, item) ->
            let orderReservations =
                Map.tryFind order state.Reservations
                |> Option.defaultValue Map.empty
            let updated =
                Map.change item (fun current ->
                    match current with
                    | Some reserved -> Some (reserved + quantity)
                    | None -> Some quantity) orderReservations
            { state with
                Reservations = Map.add order updated state.Reservations }
        | Shipped order ->
            match Map.tryFind order state.Reservations with
            | None -> state
            | Some orderReservations ->
                let totals =
                    Map.fold (fun currentTotals item quantity ->
                        subtractTotal item quantity currentTotals)
                        state.Totals orderReservations
                { Totals = totals
                  Reservations = Map.remove order state.Reservations }
        | Cancelled order ->
            { state with Reservations = Map.remove order state.Reservations }

    let private stateOf (warehouse: Warehouse) =
        warehouse.History
        |> List.rev
        |> List.fold (fun state operation -> apply operation state) emptyState

    let empty: Warehouse =
        { History = [] }

    let receive (quantity: int) (item: Item) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        if quantity < 1 then
            Error InvalidQuantity
        else
            Ok { History = Received(quantity, item) :: warehouse.History }

    let reserve (order: Order) (quantity: int) (item: Item) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        if quantity < 1 then
            Error InvalidQuantity
        else
            let state = stateOf warehouse
            let total = Map.tryFind item state.Totals |> Option.defaultValue 0
            let available = total - reservedForItem item state.Reservations
            if available < quantity then
                Error (NotEnough available)
            else
                Ok { History = Reserved(order, quantity, item) :: warehouse.History }

    let ship (order: Order) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        let state = stateOf warehouse
        if Map.containsKey order state.Reservations then
            Ok { History = Shipped order :: warehouse.History }
        else
            Error NothingReserved

    let cancel (order: Order) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        let state = stateOf warehouse
        if Map.containsKey order state.Reservations then
            Ok { History = Cancelled order :: warehouse.History }
        else
            Error NothingReserved

    let undo (warehouse: Warehouse) : Result<Warehouse, Problem> =
        match warehouse.History with
        | [] -> Error NothingToUndo
        | _ :: remaining -> Ok { History = remaining }

    let stock (item: Item) (warehouse: Warehouse) : Stock =
        let state = stateOf warehouse
        let total = Map.tryFind item state.Totals |> Option.defaultValue 0
        let reserved = reservedForItem item state.Reservations
        { Total = total; Free = total - reserved }
