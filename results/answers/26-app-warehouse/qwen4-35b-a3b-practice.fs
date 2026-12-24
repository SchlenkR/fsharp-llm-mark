module Solution

open System

/// An action that can be taken back by UNDO.
type private Undo =
    | Receive of item: string * count: int
    | Reserve of order: string * item: string * count: int
    | Ship of order: string * reserved: Map<string, int>
    | Cancel of order: string * reserved: Map<string, int>

/// The whole warehouse state.
type private State =
    { Stock: Map<string, int>
      Orders: Map<string, Map<string, int>>
      History: Undo list }

let private emptyState = { Stock = Map.empty; Orders = Map.empty; History = [] }

/// Parses a positive whole number written with digits only.
let private tryCount (s: string) =
    if s.Length > 0 && s |> Seq.forall Char.IsDigit then
        match Int32.TryParse s with
        | true, n when n > 0 -> Some n
        | _ -> None
    else
        None

/// Pieces reserved for any order of the given item.
let private reservedOf (state: State) (item: string) =
    state.Orders
    |> Map.fold (fun acc _ items -> acc + (items |> Map.tryFind item |> Option.defaultValue 0)) 0

/// Pieces in the warehouse that are not set aside for an order.
let private freeOf (state: State) (item: string) =
    (state.Stock |> Map.tryFind item |> Option.defaultValue 0) - reservedOf state item

/// Takes one undo action back.
let private applyUndo (undo: Undo) (state: State) =
    match undo with
    | Receive(item, count) ->
        let stock =
            state.Stock
            |> Map.change item (fun existing -> existing |> Option.map (fun v -> v - count))
        { state with Stock = stock }
    | Reserve(order, item, count) ->
        let items = state.Orders |> Map.tryFind order |> Option.defaultValue Map.empty
        let items' =
            items |> Map.change item (fun existing -> existing |> Option.map (fun v -> v - count))
        let orders =
            if Map.isEmpty items' then Map.remove order state.Orders
            else Map.add order items' state.Orders
        { state with Orders = orders }
    | Ship(order, reserved) ->
        let stock =
            reserved
            |> Map.fold
                (fun st item count ->
                    st |> Map.change item (fun existing -> Some((existing |> Option.defaultValue 0) + count)))
                state.Stock
        { state with Stock = stock; Orders = Map.add order reserved state.Orders }
    | Cancel(order, reserved) ->
        { state with Orders = Map.add order reserved state.Orders }

/// Runs one command line against the state and returns the reply and the new state.
let private exec (line: string) (state: State) =
    let tokens = line.Split ' '
    match tokens with
    | [| "RECEIVE"; item; countText |] ->
        match tryCount countText with
        | Some count ->
            let stock =
                state.Stock
                |> Map.change item (fun existing -> Some((existing |> Option.defaultValue 0) + count))
            ("OK", { state with Stock = stock; History = Receive(item, count) :: state.History })
        | None ->
            ("INVALID", state)
    | [| "RESERVE"; order; item; countText |] ->
        match tryCount countText with
        | Some count ->
            let free = freeOf state item
            if free >= count then
                let items = state.Orders |> Map.tryFind order |> Option.defaultValue Map.empty
                let items' =
                    items |> Map.change item (fun existing -> Some((existing |> Option.defaultValue 0) + count))
                ("OK",
                 { state with
                       Orders = Map.add order items' state.Orders
                       History = Reserve(order, item, count) :: state.History })
            else
                ($"SHORT {free}", state)
        | None ->
            ("INVALID", state)
    | [| "SHIP"; order |] ->
        match state.Orders |> Map.tryFind order with
        | Some reserved ->
            let stock =
                reserved
                |> Map.fold
                    (fun st item count ->
                        st |> Map.change item (fun existing -> Some((existing |> Option.defaultValue 0) - count)))
                    state.Stock
            ("OK",
             { state with
                   Stock = stock
                   Orders = Map.remove order state.Orders
                   History = Ship(order, reserved) :: state.History })
        | None ->
            ("UNKNOWN", state)
    | [| "CANCEL"; order |] ->
        match state.Orders |> Map.tryFind order with
        | Some reserved ->
            ("OK",
             { state with
                   Orders = Map.remove order state.Orders
                   History = Cancel(order, reserved) :: state.History })
        | None ->
            ("UNKNOWN", state)
    | [| "STOCK"; item |] ->
        let total = state.Stock |> Map.tryFind item |> Option.defaultValue 0
        let free = total - reservedOf state item
        ($"{total} {free}", state)
    | [| "UNDO" |] ->
        match state.History with
        | undo :: rest -> ("OK", applyUndo undo { state with History = rest })
        | [] -> ("NOTHING", state)
    | _ ->
        ("INVALID", state)

/// Runs the command lines against a fresh warehouse and returns one reply per line.
let run (lines: string list) : string list =
    let _, replies =
        lines
        |> List.fold
            (fun (state, acc) line ->
                let reply, state' = exec line state
                (state', reply :: acc))
            (emptyState, [])
    List.rev replies
