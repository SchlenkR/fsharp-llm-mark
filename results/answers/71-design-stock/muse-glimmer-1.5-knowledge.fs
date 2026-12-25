module Solution

open Given

type Event =
    | Received of qty: int * item: Item
    | Reserved of order: Order * qty: int * item: Item
    | Shipped of order: Order
    | Cancelled of order: Order

type Warehouse = private Warehouse of events: Event list

module Warehouse =

    let private stateOf (Warehouse events) =
        events
        |> List.rev
        |> List.fold
            (fun (totals, reservations) event ->
                match event with
                | Received (qty, item) ->
                    (Map.change item (fun previous -> Some (qty + defaultArg previous 0)) totals,
                     reservations)
                | Reserved (order, qty, item) ->
                    let orderReservations =
                        Map.tryFind order reservations |> defaultArg Map.empty

                    let newOrderReservations =
                        Map.change item (fun previous -> Some (qty + defaultArg previous 0)) orderReservations

                    (totals, Map.add order newOrderReservations reservations)
                | Shipped order ->
                    match Map.tryFind order reservations with
                    | None -> (totals, reservations)
                    | Some orderReservations ->
                        let newTotals =
                            orderReservations
                            |> Map.fold
                                (fun acc item qty ->
                                    Map.change item (fun previous -> Some (defaultArg previous 0 - qty)) acc)
                                totals

                        (newTotals, Map.remove order reservations)
                | Cancelled order ->
                    (totals, Map.remove order reservations))
            (Map.empty, Map.empty)

    let empty : Warehouse = Warehouse []

    let receive qty item (Warehouse events) =
        if qty < 1 then
            Error InvalidQuantity
        else
            Ok (Warehouse (Received (qty, item) :: events))

    let reserve order qty item (Warehouse events) =
        if qty < 1 then
            Error InvalidQuantity
        else
            let totals, reservations = stateOf (Warehouse events)

            let total = Map.tryFind item totals |> defaultArg 0

            let reserved =
                reservations
                |> Map.values
                |> Seq.sumBy (fun orderReservations -> Map.tryFind item orderReservations |> defaultArg 0)

            let free = total - reserved

            if qty > free then
                Error (NotEnough free)
            else
                Ok (Warehouse (Reserved (order, qty, item) :: events))

    let ship order (Warehouse events) =
        let _, reservations = stateOf (Warehouse events)

        if Map.containsKey order reservations then
            Ok (Warehouse (Shipped order :: events))
        else
            Error NothingReserved

    let cancel order (Warehouse events) =
        let _, reservations = stateOf (Warehouse events)

        if Map.containsKey order reservations then
            Ok (Warehouse (Cancelled order :: events))
        else
            Error NothingReserved

    let undo (Warehouse events) =
        match events with
        | [] -> Error NothingToUndo
        | _ :: rest -> Ok (Warehouse rest)

    let stock item (Warehouse events) =
        let totals, reservations = stateOf (Warehouse events)

        let total = Map.tryFind item totals |> defaultArg 0

        let reserved =
            reservations
            |> Map.values
            |> Seq.sumBy (fun orderReservations -> Map.tryFind item orderReservations |> defaultArg 0)

        { Total = total
          Free = total - reserved }
