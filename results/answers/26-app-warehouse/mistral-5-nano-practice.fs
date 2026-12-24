module Solution

open System

type private ItemStock =
    { Total: int
      Free: int }

type private Warehouse =
    { Stock: Map<string, ItemStock>
      Orders: Map<string, Map<string, int>> }

type private Session =
    { Current: Warehouse
      Undo: Warehouse list }

type private Command =
    | Receive of item: string * count: int
    | Reserve of order: string * item: string * count: int
    | Ship of order: string
    | Cancel of order: string
    | Stock of item: string
    | Undo
    | Invalid

let private tryCount (token: string) =
    let digitsOnly =
        token.Length > 0
        && (token |> Seq.forall (fun c -> c >= '0' && c <= '9'))

    if digitsOnly then
        match Int32.TryParse(token) with
        | true, value when value > 0 -> Some value
        | _ -> None
    else
        None

let private parse (line: string) =
    match line.Split([| ' ' |], StringSplitOptions.None) with
    | [| "RECEIVE"; item; count |] when item.Length > 0 ->
        match tryCount count with
        | Some value -> Receive(item, value)
        | None -> Invalid
    | [| "RESERVE"; order; item; count |] when order.Length > 0 && item.Length > 0 ->
        match tryCount count with
        | Some value -> Reserve(order, item, value)
        | None -> Invalid
    | [| "SHIP"; order |] when order.Length > 0 -> Ship order
    | [| "CANCEL"; order |] when order.Length > 0 -> Cancel order
    | [| "STOCK"; item |] when item.Length > 0 -> Stock item
    | [| "UNDO" |] -> Undo
    | _ -> Invalid

let private commit warehouse session =
    "OK", { Current = warehouse; Undo = session.Current :: session.Undo }

let private receive item count session =
    let old =
        session.Current.Stock
        |> Map.tryFind item
        |> Option.defaultValue { Total = 0; Free = 0 }

    let stock =
        Map.add item { Total = old.Total + count; Free = old.Free + count } session.Current.Stock

    commit { session.Current with Stock = stock } session

let private reserve order item count session =
    match Map.tryFind item session.Current.Stock with
    | Some old when old.Free >= count ->
        let stock =
            Map.add item { old with Free = old.Free - count } session.Current.Stock

        let reservations =
            session.Current.Orders
            |> Map.tryFind order
            |> Option.defaultValue Map.empty

        let itemCount =
            (reservations |> Map.tryFind item |> Option.defaultValue 0) + count

        let orders =
            Map.add order (Map.add item itemCount reservations) session.Current.Orders

        commit { session.Current with Stock = stock; Orders = orders } session
    | Some old -> sprintf "SHORT %d" old.Free, session
    | None -> "SHORT 0", session

let private ship order session =
    match Map.tryFind order session.Current.Orders with
    | None -> "UNKNOWN", session
    | Some reservations ->
        let stock =
            Map.fold
                (fun currentStock item count ->
                    let old = Map.find item currentStock
                    Map.add item { old with Total = old.Total - count } currentStock)
                session.Current.Stock
                reservations

        let orders = Map.remove order session.Current.Orders
        commit { session.Current with Stock = stock; Orders = orders } session

let private cancel order session =
    match Map.tryFind order session.Current.Orders with
    | None -> "UNKNOWN", session
    | Some reservations ->
        let stock =
            Map.fold
                (fun currentStock item count ->
                    let old = Map.find item currentStock
                    Map.add item { old with Free = old.Free + count } currentStock)
                session.Current.Stock
                reservations

        let orders = Map.remove order session.Current.Orders
        commit { session.Current with Stock = stock; Orders = orders } session

let private stock item session =
    match Map.tryFind item session.Current.Stock with
    | Some value -> sprintf "%d %d" value.Total value.Free, session
    | None -> "0 0", session

let private undo session =
    match session.Undo with
    | previous :: rest -> "OK", { Current = previous; Undo = rest }
    | [] -> "NOTHING", session

let private execute session command =
    match command with
    | Receive(item, count) -> receive item count session
    | Reserve(order, item, count) -> reserve order item count session
    | Ship order -> ship order session
    | Cancel order -> cancel order session
    | Stock item -> stock item session
    | Undo -> undo session
    | Invalid -> "INVALID", session

let run (commands: string list) : string list =
    let rec loop remaining session replies =
        match remaining with
        | [] -> List.rev replies
        | line :: rest ->
            let reply, nextSession = execute session (parse line)
            loop rest nextSession (reply :: replies)

    let initialWarehouse = { Stock = Map.empty; Orders = Map.empty }
    let initialSession = { Current = initialWarehouse; Undo = [] }
    loop commands initialSession []
