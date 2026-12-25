module Solution

open Given

type private State =
    { Totals: Map<Item, int>
      Reservations: Map<Order, Map<Item, int>> }

type private Change =
    | Received of Item * int
    | Reserved of Order * Item * int
    | Shipped of Order * Map<Item, int>
    | Cancelled of Order * Map<Item, int>

type Warehouse = private Warehouse of State * Change list

module Warehouse =
    let private emptyState : State =
        { Totals = Map.empty
          Reservations = Map.empty }

    let private total item state =
        state.Totals
        |> Map.tryFind item
        |> Option.defaultValue 0

    let private orderReservations order state =
        state.Reservations
        |> Map.tryFind order
        |> Option.defaultValue Map.empty

    let private reserved item state =
        state.Reservations
        |> Map.fold (fun count _ reservations ->
            count + (reservations |> Map.tryFind item |> Option.defaultValue 0)) 0

    let private free item state =
        total item state - reserved item state

    let private changeTotal item difference state =
        let updated = total item state + difference
        let totals =
            if updated = 0 then
                Map.remove item state.Totals
            else
                Map.add item updated state.Totals
        { state with Totals = totals }

    let private addToTotal item quantity totals =
        let updated = (totals |> Map.tryFind item |> Option.defaultValue 0) + quantity
        if updated = 0 then
            Map.remove item totals
        else
            Map.add item updated totals

    let private removeReservation order item quantity state =
        let reservations = orderReservations order state
        match reservations |> Map.tryFind item with
        | None -> state
        | Some current ->
            let remaining = current - quantity
            let reservations =
                if remaining = 0 then
                    Map.remove item reservations
                else
                    Map.add item remaining reservations
            let allReservations =
                if Map.isEmpty reservations then
                    Map.remove order state.Reservations
                else
                    Map.add order reservations state.Reservations
            { state with Reservations = allReservations }

    let private addReservation order item quantity state =
        let reservations = orderReservations order state
        let updated =
            (reservations |> Map.tryFind item |> Option.defaultValue 0) + quantity
        let reservations = Map.add item updated reservations
        { state with Reservations = Map.add order reservations state.Reservations }

    let private restoreReservations order reservedPieces state =
        let reservations =
            Map.fold (fun current item quantity ->
                let updated =
                    (current |> Map.tryFind item |> Option.defaultValue 0) + quantity
                Map.add item updated current) (orderReservations order state) reservedPieces
        { state with Reservations = Map.add order reservations state.Reservations }

    let empty : Warehouse = Warehouse (emptyState, [])

    let receive (quantity: int) (item: Item) (Warehouse (state, history)) : Result<Warehouse, Problem> =
        if quantity < 1 then
            Error InvalidQuantity
        else
            let state = changeTotal item quantity state
            Ok (Warehouse (state, Received (item, quantity) :: history))

    let reserve (order: Order) (quantity: int) (item: Item) (Warehouse (state, history)) : Result<Warehouse, Problem> =
        if quantity < 1 then
            Error InvalidQuantity
        else
            let available = free item state
            if available < quantity then
                Error (NotEnough available)
            else
                let state = addReservation order item quantity state
                Ok (Warehouse (state, Reserved (order, item, quantity) :: history))

    let ship (order: Order) (Warehouse (state, history)) : Result<Warehouse, Problem> =
        match state.Reservations |> Map.tryFind order with
        | None -> Error NothingReserved
        | Some reservedPieces ->
            let totals =
                Map.fold (fun totals item quantity ->
                    addToTotal item -quantity totals) state.Totals reservedPieces
            let state =
                { Totals = totals
                  Reservations = Map.remove order state.Reservations }
            Ok (Warehouse (state, Shipped (order, reservedPieces) :: history))

    let cancel (order: Order) (Warehouse (state, history)) : Result<Warehouse, Problem> =
        match state.Reservations |> Map.tryFind order with
        | None -> Error NothingReserved
        | Some reservedPieces ->
            let state = { state with Reservations = Map.remove order state.Reservations }
            Ok (Warehouse (state, Cancelled (order, reservedPieces) :: history))

    let undo (Warehouse (state, history)) : Result<Warehouse, Problem> =
        match history with
        | [] -> Error NothingToUndo
        | change :: rest ->
            let state =
                match change with
                | Received (item, quantity) ->
                    changeTotal item -quantity state
                | Reserved (order, item, quantity) ->
                    removeReservation order item quantity state
                | Shipped (order, reservedPieces) ->
                    let totals =
                        Map.fold (fun totals item quantity ->
                            addToTotal item quantity totals) state.Totals reservedPieces
                    restoreReservations order reservedPieces { state with Totals = totals }
                | Cancelled (order, reservedPieces) ->
                    restoreReservations order reservedPieces state
            Ok (Warehouse (state, rest))

    let stock (item: Item) (Warehouse (state, _)) : Stock =
        let total = total item state
        { Total = total
          Free = total - reserved item state }
