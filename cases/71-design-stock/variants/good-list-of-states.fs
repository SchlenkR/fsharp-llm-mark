module Solution

open Given

type private Reservation = { Order: Order; Item: Item; Quantity: int }
type private State = { Pieces: Map<Item, int>; Reservations: Reservation list }
type Warehouse = private Warehouse of current: State * earlier: State list

module Warehouse =
    let empty = Warehouse ({ Pieces = Map.empty; Reservations = [] }, [])

    let private stockOf item state =
        let total = state.Pieces |> Map.tryFind item |> Option.defaultValue 0
        let reserved = state.Reservations |> List.filter (fun it -> it.Item = item) |> List.sumBy _.Quantity
        { Total = total; Free = total - reserved }

    let private add item quantity state =
        { state with Pieces = Map.add item ((stockOf item state).Total + quantity) state.Pieces }

    let private change (step: State -> Result<State, Problem>) (Warehouse (current, earlier)) =
        step current |> Result.map (fun next -> Warehouse (next, current :: earlier))

    let private release order state =
        match state.Reservations |> List.partition (fun it -> it.Order = order) with
        | [], _ -> Error NothingReserved
        | released, kept -> Ok (released, { state with Reservations = kept })

    let stock item (Warehouse (current, _)) = stockOf item current

    let receive quantity item =
        change (fun state -> if quantity < 1 then Error InvalidQuantity else Ok (add item quantity state))

    let reserve order quantity item =
        change (fun state ->
            match (stockOf item state).Free with
            | _ when quantity < 1 -> Error InvalidQuantity
            | free when free < quantity -> Error (NotEnough free)
            | _ -> Ok { state with Reservations = { Order = order; Item = item; Quantity = quantity } :: state.Reservations })

    let ship order =
        change (release order >> Result.map (fun (released, rest) -> List.fold (fun state it -> add it.Item -it.Quantity state) rest released))

    let cancel order = change (release order >> Result.map snd)

    let undo (Warehouse (_, earlier)) =
        match earlier with
        | previous :: older -> Ok (Warehouse (previous, older))
        | [] -> Error NothingToUndo
