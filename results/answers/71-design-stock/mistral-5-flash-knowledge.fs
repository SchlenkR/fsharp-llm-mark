module Solution

open Given

type private Operation =
    | Receive of int * Item
    | Reserve of Order * int * Item
    | Ship of Order
    | Cancel of Order

type Warehouse =
    private
    | MkWarehouse of Operation list

type private State =
    { Totals: Map<Item, int>
      Reservations: Map<Order * Item, int> }

module Warehouse =

    let private emptyState : State =
        { Totals = Map.empty
          Reservations = Map.empty }

    let private totalFor (item: Item) (state: State) : int =
        state.Totals
        |> Map.tryFind item
        |> Option.defaultValue 0

    let private reservedForItem (item: Item) (state: State) : int =
        Map.fold
            (fun total (_, reservedItem) quantity ->
                if reservedItem = item then total + quantity else total)
            0
            state.Reservations

    let private freeFor (item: Item) (state: State) : int =
        totalFor item state - reservedForItem item state

    let private reservationsFor (order: Order) (state: State) : (Item * int) list =
        state.Reservations
        |> Map.toList
        |> List.choose (fun ((reservedOrder, item), quantity) ->
            if reservedOrder = order then Some (item, quantity) else None)

    let private apply (operation: Operation) (state: State) : State =
        match operation with
        | Receive (quantity, item) ->
            let total = totalFor item state
            { state with Totals = Map.add item (total + quantity) state.Totals }
        | Reserve (order, quantity, item) ->
            let key = (order, item)
            let reserved =
                state.Reservations
                |> Map.tryFind key
                |> Option.defaultValue 0
            { state with Reservations = Map.add key (reserved + quantity) state.Reservations }
        | Ship order ->
            let reservations = reservationsFor order state
            let totals =
                List.fold
                    (fun totals (item, quantity) ->
                        let remaining = (Map.find item totals) - quantity
                        if remaining = 0 then
                            Map.remove item totals
                        else
                            Map.add item remaining totals)
                    state.Totals
                    reservations
            let remainingReservations =
                List.fold
                    (fun reservationsMap (item, _) ->
                        Map.remove (order, item) reservationsMap)
                    state.Reservations
                    reservations
            { Totals = totals
              Reservations = remainingReservations }
        | Cancel order ->
            let reservations = reservationsFor order state
            let remainingReservations =
                List.fold
                    (fun reservationsMap (item, _) ->
                        Map.remove (order, item) reservationsMap)
                    state.Reservations
                    reservations
            { state with Reservations = remainingReservations }

    let private currentState (MkWarehouse operations) : State =
        List.fold
            (fun state operation -> apply operation state)
            emptyState
            (List.rev operations)

    let private addToHistory (operation: Operation) (MkWarehouse operations) : Warehouse =
        MkWarehouse (operation :: operations)

    let empty : Warehouse = MkWarehouse []

    let receive (quantity: int) (item: Item) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        if quantity < 1 then
            Error InvalidQuantity
        else
            Ok (addToHistory (Receive (quantity, item)) warehouse)

    let reserve (order: Order) (quantity: int) (item: Item) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        if quantity < 1 then
            Error InvalidQuantity
        else
            let state = currentState warehouse
            let free = freeFor item state
            if free < quantity then
                Error (NotEnough free)
            else
                Ok (addToHistory (Reserve (order, quantity, item)) warehouse)

    let ship (order: Order) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        let state = currentState warehouse
        if List.isEmpty (reservationsFor order state) then
            Error NothingReserved
        else
            Ok (addToHistory (Ship order) warehouse)

    let cancel (order: Order) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        let state = currentState warehouse
        if List.isEmpty (reservationsFor order state) then
            Error NothingReserved
        else
            Ok (addToHistory (Cancel order) warehouse)

    let undo (warehouse: Warehouse) : Result<Warehouse, Problem> =
        match warehouse with
        | MkWarehouse [] ->
            Error NothingToUndo
        | MkWarehouse (_ :: operations) ->
            Ok (MkWarehouse operations)

    let stock (item: Item) (warehouse: Warehouse) : Stock =
        let state = currentState warehouse
        let total = totalFor item state
        { Total = total
          Free = total - reservedForItem item state }
