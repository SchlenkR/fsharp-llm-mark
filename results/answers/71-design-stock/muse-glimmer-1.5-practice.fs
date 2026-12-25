module Solution

open Given

type private State =
    { Totals: Map<Item, int>
      Reservations: Map<Order, Map<Item, int>> }

type Warehouse =
    private
    | Warehouse of State * State list

module Warehouse =

    let private reservedForItem (item: Item) (state: State) : int =
        state.Reservations
        |> Map.toSeq
        |> Seq.sumBy (fun (_, byItem) -> Map.tryFind item byItem |> Option.defaultValue 0)

    let private freeFor (item: Item) (state: State) : int =
        (Map.tryFind item state.Totals |> Option.defaultValue 0) - reservedForItem item state

    let private advance (state: State) (history: State list) (newState: State) : Warehouse =
        Warehouse (newState, state :: history)

    let empty : Warehouse =
        Warehouse
            ( { Totals = Map.empty
                Reservations = Map.empty }
            , [] )

    let receive (quantity: int) (item: Item) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        if quantity < 1 then
            Error InvalidQuantity
        else
            match warehouse with
            | Warehouse (state, history) ->
                let newTotals =
                    Map.add
                        item
                        ((Map.tryFind item state.Totals |> Option.defaultValue 0) + quantity)
                        state.Totals

                Ok (advance state history { state with Totals = newTotals })

    let reserve
        (order: Order)
        (quantity: int)
        (item: Item)
        (warehouse: Warehouse)
        : Result<Warehouse, Problem> =
        if quantity < 1 then
            Error InvalidQuantity
        else
            match warehouse with
            | Warehouse (state, history) ->
                let free = freeFor item state

                if quantity > free then
                    Error (NotEnough free)
                else
                    let newReservations =
                        Map.change
                            order
                            (fun maybeByItem ->
                                Some(
                                    Map.change
                                        item
                                        (fun maybeQty -> Some((Option.defaultValue 0 maybeQty) + quantity))
                                        (Option.defaultValue Map.empty maybeByItem)
                                ))
                            state.Reservations

                    Ok (advance state history { state with Reservations = newReservations })

    let ship (order: Order) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        match warehouse with
        | Warehouse (state, history) ->
            match Map.tryFind order state.Reservations with
            | None -> Error NothingReserved
            | Some byItem when Map.isEmpty byItem -> Error NothingReserved
            | Some byItem ->
                let newTotals =
                    byItem
                    |> Map.fold
                        (fun totals item qty ->
                            let newTotal =
                                (Map.tryFind item totals |> Option.defaultValue 0) - qty

                            if newTotal = 0 then
                                Map.remove item totals
                            else
                                Map.add item newTotal totals)
                        state.Totals

                let newState =
                    { Totals = newTotals
                      Reservations = Map.remove order state.Reservations }

                Ok (advance state history newState)

    let cancel (order: Order) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        match warehouse with
        | Warehouse (state, history) ->
            match Map.tryFind order state.Reservations with
            | None -> Error NothingReserved
            | Some byItem when Map.isEmpty byItem -> Error NothingReserved
            | Some _ ->
                let newState =
                    { state with Reservations = Map.remove order state.Reservations }

                Ok (advance state history newState)

    let undo (warehouse: Warehouse) : Result<Warehouse, Problem> =
        match warehouse with
        | Warehouse (_, []) -> Error NothingToUndo
        | Warehouse (state, previous :: rest) -> Ok (Warehouse (previous, rest))

    let stock (item: Item) (warehouse: Warehouse) : Stock =
        match warehouse with
        | Warehouse (state, _) ->
            let total = Map.tryFind item state.Totals |> Option.defaultValue 0
            { Total = total
              Free = total - reservedForItem item state }
