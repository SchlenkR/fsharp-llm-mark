module Solution

open System

type private Warehouse =
    { Total: Map<string, int>
      Reserved: Map<string, int>
      Orders: Map<string, Map<string, int>> }

let private emptyWarehouse =
    { Total = Map.empty
      Reserved = Map.empty
      Orders = Map.empty }

let private amount key table =
    Map.tryFind key table |> Option.defaultValue 0

let private addAmount key value table =
    Map.add key (amount key table + value) table

let private tryCount (text: string) =
    if text.Length > 0 && text |> Seq.forall (fun c -> c >= '0' && c <= '9') then
        match Int32.TryParse text with
        | true, value when value > 0 -> Some value
        | _ -> None
    else
        None

let private removeOrder ship order (quantities: Map<string, int>) (state: Warehouse) =
    let totals, reserved =
        Map.fold
            (fun (totals, reserved) item count ->
                let totals =
                    if ship then addAmount item -count totals else totals
                totals, addAmount item -count reserved)
            (state.Total, state.Reserved)
            quantities

    { Total = totals
      Reserved = reserved
      Orders = Map.remove order state.Orders }

let private execute (line: string) state history =
    let tokens = if isNull line then [||] else line.Split(' ')

    match List.ofArray tokens with
    | [ "RECEIVE"; item; countText ] ->
        match tryCount countText with
        | Some count ->
            let next = { state with Total = addAmount item count state.Total }
            "OK", next, state :: history
        | None -> "INVALID", state, history
    | [ "RESERVE"; order; item; countText ] ->
        match tryCount countText with
        | Some count ->
            let free = amount item state.Total - amount item state.Reserved
            if count <= free then
                let orderItems =
                    state.Orders
                    |> Map.tryFind order
                    |> Option.defaultValue Map.empty
                    |> addAmount item count
                let next =
                    { state with
                        Reserved = addAmount item count state.Reserved
                        Orders = Map.add order orderItems state.Orders }
                "OK", next, state :: history
            else
                $"SHORT {free}", state, history
        | None -> "INVALID", state, history
    | [ "SHIP"; order ] ->
        match Map.tryFind order state.Orders with
        | Some quantities ->
            let next = removeOrder true order quantities state
            "OK", next, state :: history
        | None -> "UNKNOWN", state, history
    | [ "CANCEL"; order ] ->
        match Map.tryFind order state.Orders with
        | Some quantities ->
            let next = removeOrder false order quantities state
            "OK", next, state :: history
        | None -> "UNKNOWN", state, history
    | [ "STOCK"; item ] ->
        let total = amount item state.Total
        let free = total - amount item state.Reserved
        $"{total} {free}", state, history
    | [ "UNDO" ] ->
        match history with
        | previous :: remaining -> "OK", previous, remaining
        | [] -> "NOTHING", state, history
    | _ -> "INVALID", state, history

let run (lines: string list) : string list =
    let rec loop remaining state history replies =
        match remaining with
        | [] -> List.rev replies
        | line :: rest ->
            let reply, next, nextHistory = execute line state history
            loop rest next nextHistory (reply :: replies)

    loop lines emptyWarehouse [] []
