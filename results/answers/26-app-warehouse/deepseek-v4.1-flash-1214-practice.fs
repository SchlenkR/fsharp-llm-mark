module Solution

type private Warehouse =
    { Stock: Map<string, int>
      Orders: Map<string, Map<string, int>> }

let private emptyWarehouse =
    { Stock = Map.empty
      Orders = Map.empty }

let private tryCount (token: string) =
    if token.Length > 0 && token |> Seq.forall (fun c -> c >= '0' && c <= '9') then
        match System.Int32.TryParse token with
        | true, n when n > 0 -> Some n
        | _ -> None
    else
        None

let private reservedFor (item: string) (w: Warehouse) =
    w.Orders
    |> Map.fold (fun acc _ items -> acc + (items |> Map.tryFind item |> Option.defaultValue 0)) 0

let private freeFor (item: string) (w: Warehouse) =
    (w.Stock |> Map.tryFind item |> Option.defaultValue 0) - reservedFor item w

let private receive item count (w: Warehouse) =
    { w with Stock = w.Stock |> Map.add item ((w.Stock |> Map.tryFind item |> Option.defaultValue 0) + count) }

let private reserve order item count (w: Warehouse) =
    let items = w.Orders |> Map.tryFind order |> Option.defaultValue Map.empty
    let updated = items |> Map.add item ((items |> Map.tryFind item |> Option.defaultValue 0) + count)
    { w with Orders = w.Orders |> Map.add order updated }

let private ship order (w: Warehouse) =
    let items = w.Orders |> Map.find order
    let stock =
        items
        |> Map.fold (fun s item count ->
            s |> Map.add item ((s |> Map.tryFind item |> Option.defaultValue 0) - count)) w.Stock
    { Stock = stock; Orders = w.Orders |> Map.remove order }

let private cancel order (w: Warehouse) =
    { w with Orders = w.Orders |> Map.remove order }

let private execute (line: string) (w: Warehouse, history: Warehouse list) =
    let tokens = line.Split(' ')
    match tokens with
    | [| "RECEIVE"; item; countToken |] ->
        match tryCount countToken with
        | Some count -> "OK", (receive item count w, w :: history)
        | None -> "INVALID", (w, history)
    | [| "RESERVE"; order; item; countToken |] ->
        match tryCount countToken with
        | Some count ->
            let free = freeFor item w
            if count <= free then
                "OK", (reserve order item count w, w :: history)
            else
                sprintf "SHORT %d" free, (w, history)
        | None -> "INVALID", (w, history)
    | [| "SHIP"; order |] ->
        if w.Orders |> Map.containsKey order then
            "OK", (ship order w, w :: history)
        else
            "UNKNOWN", (w, history)
    | [| "CANCEL"; order |] ->
        if w.Orders |> Map.containsKey order then
            "OK", (cancel order w, w :: history)
        else
            "UNKNOWN", (w, history)
    | [| "STOCK"; item |] ->
        let total = w.Stock |> Map.tryFind item |> Option.defaultValue 0
        let free = freeFor item w
        sprintf "%d %d" total free, (w, history)
    | [| "UNDO" |] ->
        match history with
        | previous :: rest -> "OK", (previous, rest)
        | [] -> "NOTHING", (w, history)
    | _ -> "INVALID", (w, history)

let run (lines: string list) : string list =
    let (_, replies) =
        lines
        |> List.fold (fun ((w, history), replies) line ->
            let reply, next = execute line (w, history)
            next, reply :: replies) ((emptyWarehouse, []), [])
    List.rev replies
