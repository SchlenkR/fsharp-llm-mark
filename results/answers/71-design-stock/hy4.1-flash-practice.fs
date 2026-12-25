module Solution

open Given

/// A single successful operation that can be taken back by undo.
/// The history of a warehouse stores each such operation exactly once,
/// newest first; all current stock and reservation facts are derived from it.
type private Event =
    | Received of quantity: int * item: Item
    | Reserved of order: Order * quantity: int * item: Item
    | Shipped of order: Order
    | Cancelled of order: Order

/// An opaque warehouse. Clients can only create and change it through
/// the functions in the Warehouse module.
type Warehouse = private { History: Event list }

module Warehouse =

    type private State =
        { Totals: Map<Item, int>
          Reservations: Map<Order, Map<Item, int>> }

    let private emptyState =
        { Totals = Map.empty
          Reservations = Map.empty }

    let private addQuantity item delta totals =
        let current = Map.tryFind item totals |> Option.defaultValue 0
        let next = current + delta
        if next = 0 then Map.remove item totals else Map.add item next totals

    let private addReservation order item delta reservations =
        let items = Map.tryFind order reservations |> Option.defaultValue Map.empty
        let current = Map.tryFind item items |> Option.defaultValue 0
        let next = current + delta
        let items =
            if next = 0 then Map.remove item items else Map.add item next items
        if Map.isEmpty items then
            Map.remove order reservations
        else
            Map.add order items reservations

    let private applyEvent (state: State) event =
        match event with
        | Received (quantity, item) ->
            { state with Totals = addQuantity item quantity state.Totals }
        | Reserved (order, quantity, item) ->
            { state with Reservations = addReservation order item quantity state.Reservations }
        | Shipped order ->
            match Map.tryFind order state.Reservations with
            | None -> state
            | Some items ->
                let totals =
                    items
                    |> Map.fold (fun totals item quantity ->
                        addQuantity item (-quantity) totals) state.Totals
                { Totals = totals
                  Reservations = Map.remove order state.Reservations }
        | Cancelled order ->
            { state with Reservations = Map.remove order state.Reservations }

    let private stateOf (history: Event list) =
        history
        |> List.rev
        |> List.fold applyEvent emptyState

    let private totalOf item (state: State) =
        Map.tryFind item state.Totals |> Option.defaultValue 0

    let private reservedOfItem item (state: State) =
        state.Reservations
        |> Map.fold (fun total _ byItem ->
            total + (Map.tryFind item byItem |> Option.defaultValue 0)) 0

    let private freeOfItem item (state: State) =
        totalOf item state - reservedOfItem item state

    let empty = { History = [] }

    let receive quantity item warehouse =
        if quantity < 1 then
            Error InvalidQuantity
        else
            Ok { warehouse with History = Received (quantity, item) :: warehouse.History }

    let reserve order quantity item warehouse =
        if quantity < 1 then
            Error InvalidQuantity
        else
            let free = warehouse.History |> stateOf |> freeOfItem item
            if free < quantity then
                Error (NotEnough free)
            else
                Ok { warehouse with History = Reserved (order, quantity, item) :: warehouse.History }

    let ship order warehouse =
        let state = stateOf warehouse.History
        if Map.containsKey order state.Reservations then
            Ok { warehouse with History = Shipped order :: warehouse.History }
        else
            Error NothingReserved

    let cancel order warehouse =
        let state = stateOf warehouse.History
        if Map.containsKey order state.Reservations then
            Ok { warehouse with History = Cancelled order :: warehouse.History }
        else
            Error NothingReserved

    let undo warehouse =
        match warehouse.History with
        | [] -> Error NothingToUndo
        | _ :: earlier -> Ok { warehouse with History = earlier }

    let stock item warehouse =
        let state = stateOf warehouse.History
        let total = totalOf item state
        { Total = total
          Free = total - reservedOfItem item state }
