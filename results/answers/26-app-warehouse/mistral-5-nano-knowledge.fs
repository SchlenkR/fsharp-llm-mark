module Solution

type Item = string
type Order = string

type WarehouseState =
    {
        Totals: Map<Item, int>
        Reserved: Map<Item, int>
        Orders: Map<Order, Map<Item, int>>
    }

let private emptyState =
    {
        Totals = Map.empty
        Reserved = Map.empty
        Orders = Map.empty
    }

let private totalFor item state =
    Map.tryFind item state.Totals |> Option.defaultValue 0

let private reservedFor item state =
    Map.tryFind item state.Reserved |> Option.defaultValue 0

let private freeFor item state =
    totalFor item state - reservedFor item state

let private receive item count state =
    let total = totalFor item state
    { state with
        Totals = Map.add item (total + count) state.Totals }

let private reserve order item count state =
    let free = freeFor item state

    if count > free then
        None
    else
        let reserved = reservedFor item state
        let orderItems =
            match Map.tryFind order state.Orders with
            | Some items -> items
            | None -> Map.empty
        let itemCount =
            Map.tryFind item orderItems |> Option.defaultValue 0

        Some
            { state with
                Reserved = Map.add item (reserved + count) state.Reserved
                Orders =
                    Map.add order (Map.add item (itemCount + count) orderItems)
                        state.Orders }

let private ship order state =
    match Map.tryFind order state.Orders with
    | None -> None
    | Some orderItems ->
        let totals, reserved =
            Map.fold
                (fun (totals, reserved) item count ->
                    Map.add item (Map.find item totals - count) totals,
                    Map.add item (Map.find item reserved - count) reserved)
                (state.Totals, state.Reserved)
                orderItems

        Some
            { state with
                Totals = totals
                Reserved = reserved
                Orders = Map.remove order state.Orders }

let private cancel order state =
    match Map.tryFind order state.Orders with
    | None -> None
    | Some orderItems ->
        let reserved =
            Map.fold
                (fun reserved item count ->
                    Map.add item (Map.find item reserved - count) reserved)
                state.Reserved
                orderItems

        Some
            { state with
                Reserved = reserved
                Orders = Map.remove order state.Orders }

let private tryParseCount text =
    if text.Length > 0 &&
       (text |> Seq.forall (fun c -> c >= '0' && c <= '9')) then
        match System.Int32.TryParse text with
        | true, value when value > 0 -> Some value
        | _ -> None
    else
        None

let private processLine line state undoLog =
    let invalid = "INVALID", state, undoLog
    let tokens = line.Split([| ' ' |], System.StringSplitOptions.None)

    if tokens |> Array.exists (fun token -> token.Length = 0) then
        invalid
    else
        match tokens with
        | [| "RECEIVE"; item; countText |] ->
            match tryParseCount countText with
            | Some count ->
                "OK", receive item count state, state :: undoLog
            | None -> invalid
        | [| "RESERVE"; order; item; countText |] ->
            match tryParseCount countText with
            | Some count ->
                match reserve order item count state with
                | Some updated -> "OK", updated, state :: undoLog
                | None -> sprintf "SHORT %d" (freeFor item state), state, undoLog
            | None -> invalid
        | [| "SHIP"; order |] ->
            match ship order state with
            | Some updated -> "OK", updated, state :: undoLog
            | None -> "UNKNOWN", state, undoLog
        | [| "CANCEL"; order |] ->
            match cancel order state with
            | Some updated -> "OK", updated, state :: undoLog
            | None -> "UNKNOWN", state, undoLog
        | [| "STOCK"; item |] ->
            sprintf "%d %d" (totalFor item state) (freeFor item state),
            state,
            undoLog
        | [| "UNDO" |] ->
            match undoLog with
            | [] -> "NOTHING", state, undoLog
            | previous :: remaining -> "OK", previous, remaining
        | _ -> invalid

let run lines =
    let rec loop remaining state undoLog replies =
        match remaining with
        | [] -> List.rev replies
        | line :: rest ->
            let reply, updatedState, updatedUndoLog =
                processLine line state undoLog
            loop rest updatedState updatedUndoLog (reply :: replies)

    loop lines emptyState [] []
