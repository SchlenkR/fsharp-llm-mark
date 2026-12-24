module Solution

open System
open System.Globalization

type private UndoAction =
    | UndoReceive of item: string * count: int
    | UndoReserve of order: string * item: string * count: int
    | UndoCancel of order: string * reservations: Map<string, int>
    | UndoShip of order: string * reservations: Map<string, int>

type private Warehouse = {
    Stock: Map<string, int>
    Orders: Map<string, Map<string, int>>
    History: UndoAction list
}

type private Command =
    | Receive of item: string * count: int
    | Reserve of order: string * item: string * count: int
    | Ship of order: string
    | Cancel of order: string
    | Stock of item: string
    | Undo
    | Invalid

let private splitLine (line: string) : string list option =
    if String.IsNullOrEmpty line then
        None
    else
        let parts = line.Split(' ')
        if parts |> Array.exists (fun part -> String.IsNullOrEmpty part) then
            None
        else
            Some (List.ofArray parts)

let private tryPositiveCount (text: string) : int option =
    if not (String.IsNullOrEmpty text)
       && text |> Seq.forall (fun c -> c >= '0' && c <= '9') then
        match Int32.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture) with
        | true, value when value > 0 -> Some value
        | _ -> None
    else
        None

let private parseCommand (line: string) : Command =
    match splitLine line with
    | None -> Invalid
    | Some tokens ->
        match tokens with
        | ["RECEIVE"; item; countText] ->
            match tryPositiveCount countText with
            | Some count -> Receive(item, count)
            | None -> Invalid
        | ["RESERVE"; order; item; countText] ->
            match tryPositiveCount countText with
            | Some count -> Reserve(order, item, count)
            | None -> Invalid
        | ["SHIP"; order] ->
            Ship order
        | ["CANCEL"; order] ->
            Cancel order
        | ["STOCK"; item] ->
            Stock item
        | ["UNDO"] ->
            Undo
        | _ ->
            Invalid

let private adjustStock (stock: Map<string, int>) (item: string) (delta: int) : Map<string, int> =
    let current = Map.tryFind item stock |> Option.defaultValue 0
    let next = current + delta
    if next = 0 then
        Map.remove item stock
    else
        Map.add item next stock

let private totalPieces (state: Warehouse) (item: string) : int =
    Map.tryFind item state.Stock |> Option.defaultValue 0

let private freePieces (state: Warehouse) (item: string) : int =
    let total = totalPieces state item
    let reserved =
        state.Orders
        |> Map.toSeq
        |> Seq.sumBy (fun (_, items) ->
            Map.tryFind item items |> Option.defaultValue 0)
    total - reserved

let private applyUndo (action: UndoAction) (state: Warehouse) : Warehouse =
    match action with
    | UndoReceive(item, count) ->
        { state with
            Stock = adjustStock state.Stock item -count }
    | UndoReserve(order, item, count) ->
        let items =
            Map.tryFind order state.Orders
            |> Option.defaultValue Map.empty
        let current = Map.tryFind item items |> Option.defaultValue 0
        let next = current - count
        let items' =
            if next <= 0 then
                Map.remove item items
            else
                Map.add item next items
        let orders' =
            if Map.isEmpty items' then
                Map.remove order state.Orders
            else
                Map.add order items' state.Orders
        { state with Orders = orders' }
    | UndoCancel(order, reservations) ->
        { state with
            Orders = Map.add order reservations state.Orders }
    | UndoShip(order, reservations) ->
        let stock' =
            reservations
            |> Map.fold (fun stock item count ->
                adjustStock stock item count) state.Stock
        let orders' = Map.add order reservations state.Orders
        { state with
            Stock = stock'
            Orders = orders' }

let private execute (command: Command) (state: Warehouse) : string * Warehouse =
    match command with
    | Invalid ->
        "INVALID", state
    | Stock item ->
        let total = totalPieces state item
        let free = freePieces state item
        (sprintf "%d %d" total free), state
    | Receive(item, count) ->
        let stock' = adjustStock state.Stock item count
        let history' = UndoReceive(item, count) :: state.History
        "OK", { state with Stock = stock'; History = history' }
    | Reserve(order, item, count) ->
        let free = freePieces state item
        if free < count then
            (sprintf "SHORT %d" free), state
        else
            let items =
                Map.tryFind order state.Orders
                |> Option.defaultValue Map.empty
            let current = Map.tryFind item items |> Option.defaultValue 0
            let items' = Map.add item (current + count) items
            let orders' = Map.add order items' state.Orders
            let history' = UndoReserve(order, item, count) :: state.History
            "OK", { state with Orders = orders'; History = history' }
    | Ship order ->
        match Map.tryFind order state.Orders with
        | None ->
            "UNKNOWN", state
        | Some items when Map.isEmpty items ->
            "UNKNOWN", state
        | Some items ->
            let stock' =
                items
                |> Map.fold (fun stock item count ->
                    adjustStock stock item -count) state.Stock
            let orders' = Map.remove order state.Orders
            let history' = UndoShip(order, items) :: state.History
            "OK", { state with Stock = stock'; Orders = orders'; History = history' }
    | Cancel order ->
        match Map.tryFind order state.Orders with
        | None ->
            "UNKNOWN", state
        | Some items when Map.isEmpty items ->
            "UNKNOWN", state
        | Some items ->
            let orders' = Map.remove order state.Orders
            let history' = UndoCancel(order, items) :: state.History
            "OK", { state with Orders = orders'; History = history' }
    | Undo ->
        match state.History with
        | [] ->
            "NOTHING", state
        | action :: rest ->
            let restored = applyUndo action { state with History = rest }
            "OK", restored

let run (lines: string list) : string list =
    let initial : Warehouse = {
        Stock = Map.empty
        Orders = Map.empty
        History = []
    }

    let folder (state, reversedReplies) (line: string) =
        let command = parseCommand line
        let reply, nextState = execute command state
        nextState, reply :: reversedReplies

    let _, reversedReplies = List.fold folder (initial, []) lines
    List.rev reversedReplies
