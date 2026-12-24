module Solution

type Change =
    | Receive of item: string * count: int
    | Reserve of order: string * item: string * count: int
    | Ship of order: string
    | Cancel of order: string

type Command =
    | Change of Change
    | Stock of item: string
    | Undo

type Refusal =
    | Short of free: int
    | UnknownOrder

type Reservation = { Order: string; Item: string; Count: int }

type Warehouse = { Stock: Map<string, int>; Reservations: Reservation list }

module Warehouse =
    let empty = { Stock = Map.empty; Reservations = [] }

    let onHand item warehouse =
        warehouse.Stock |> Map.tryFind item |> Option.defaultValue 0

    let free item warehouse =
        let reserved = warehouse.Reservations |> List.filter (fun it -> it.Item = item) |> List.sumBy _.Count
        onHand item warehouse - reserved

    let private add item count warehouse =
        { warehouse with Stock = Map.add item (onHand item warehouse + count) warehouse.Stock }

    let private release order warehouse =
        match warehouse.Reservations |> List.partition (fun it -> it.Order = order) with
        | [], _ -> Error UnknownOrder
        | released, kept -> Ok (released, { warehouse with Reservations = kept })

    let apply change warehouse =
        match change with
        | Receive (item, count) -> Ok (add item count warehouse)
        | Reserve (order, item, count) ->
            match free item warehouse with
            | available when available < count -> Error (Short available)
            | _ -> Ok { warehouse with Reservations = { Order = order; Item = item; Count = count } :: warehouse.Reservations }
        | Cancel order -> release order warehouse |> Result.map snd
        | Ship order ->
            release order warehouse
            |> Result.map (fun (released, rest) -> List.fold (fun state it -> add it.Item -it.Count state) rest released)

let (|Count|_|) (text: string) =
    match text |> Seq.forall System.Char.IsAsciiDigit, System.Int32.TryParse text with
    | true, (true, count) when count > 0 -> Some count
    | _ -> None

let parse (line: string) =
    match line.Split ' ' |> List.ofArray with
    | tokens when List.contains "" tokens -> None
    | ["RECEIVE"; item; Count count] -> Some (Change (Receive (item, count)))
    | ["RESERVE"; order; item; Count count] -> Some (Change (Reserve (order, item, count)))
    | ["SHIP"; order] -> Some (Change (Ship order))
    | ["CANCEL"; order] -> Some (Change (Cancel order))
    | ["STOCK"; item] -> Some (Stock item)
    | ["UNDO"] -> Some Undo
    | _ -> None

let run lines =
    let step (current, earlier) line =
        match parse line, earlier with
        | None, _ -> "INVALID", (current, earlier)
        | Some (Stock item), _ -> $"{Warehouse.onHand item current} {Warehouse.free item current}", (current, earlier)
        | Some Undo, [] -> "NOTHING", (current, earlier)
        | Some Undo, previous :: older -> "OK", (previous, older)
        | Some (Change change), _ ->
            match Warehouse.apply change current with
            | Ok next -> "OK", (next, current :: earlier)
            | Error (Short free) -> $"SHORT {free}", (current, earlier)
            | Error UnknownOrder -> "UNKNOWN", (current, earlier)

    lines |> List.mapFold step (Warehouse.empty, []) |> fst
