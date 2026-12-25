module Solution

open Given

type Warehouse = private {
    Pieces: Map<Item, int>
    Reservations: Map<Order, (Item * int) list>
    Previous: Warehouse option
}

module Warehouse =
    let empty = { Pieces = Map.empty; Reservations = Map.empty; Previous = None }

    let private total item warehouse =
        warehouse.Pieces |> Map.tryFind item |> Option.defaultValue 0

    let private add item quantity warehouse =
        { warehouse with Pieces = Map.add item (total item warehouse + quantity) warehouse.Pieces }

    let private reservationsOf order warehouse =
        warehouse.Reservations |> Map.tryFind order |> Option.defaultValue []

    let private release order warehouse =
        match reservationsOf order warehouse with
        | [] -> Error NothingReserved
        | released -> Ok (released, { warehouse with Reservations = Map.remove order warehouse.Reservations })

    let private after previous next = { next with Previous = Some previous }

    let stock item warehouse =
        let reserved =
            warehouse.Reservations.Values
            |> Seq.concat
            |> Seq.sumBy (fun (it, quantity) -> if it = item then quantity else 0)

        { Total = total item warehouse; Free = total item warehouse - reserved }

    let receive quantity item warehouse =
        if quantity < 1 then
            Error InvalidQuantity
        else
            warehouse |> add item quantity |> after warehouse |> Ok

    let reserve order quantity item warehouse =
        let free = (stock item warehouse).Free

        if quantity < 1 then
            Error InvalidQuantity
        elif quantity > free then
            Error (NotEnough free)
        else
            let reservations = (item, quantity) :: reservationsOf order warehouse
            { warehouse with Reservations = Map.add order reservations warehouse.Reservations } |> after warehouse |> Ok

    let ship order warehouse =
        release order warehouse
        |> Result.map (fun (released, rest) ->
            released
            |> List.fold (fun state (item, quantity) -> add item -quantity state) rest
            |> after warehouse)

    let cancel order warehouse =
        release order warehouse |> Result.map (snd >> after warehouse)

    let undo warehouse =
        match warehouse.Previous with
        | Some previous -> Ok { previous with Reservations = warehouse.Reservations }
        | None -> Error NothingToUndo
