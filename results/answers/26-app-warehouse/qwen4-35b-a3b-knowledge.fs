module Solution

open System

type private Command =
    | Receive of item: string * count: int
    | Reserve of order: string * item: string * count: int
    | Ship of order: string
    | Cancel of order: string
    | Stock of item: string
    | Undo

type private Entry =
    | Received of item: string * count: int
    | Reserved of order: string * item: string * count: int
    | Shipped of order: string * pairs: (string * int) list
    | Cancelled of order: string * pairs: (string * int) list

type private State =
    { Stock: Map<string, int>
      Reservations: Map<string, Map<string, int>>
      Log: Entry list }

let private empty = { Stock = Map.empty; Reservations = Map.empty; Log = [] }

let private parseCount (text: string) : int option =
    if text.Length > 0 && text |> String.forall (fun c -> c >= '0' && c <= '9') then
        match Int32.TryParse(text) with
        | true, n when n > 0 -> Some n
        | _ -> None
    else
        None

let private parseLine (line: string) : Command option =
    let tokens = line.Split([| ' ' |], StringSplitOptions.None)
    if Array.contains "" tokens then
        None
    else
        match tokens with
        | [| "RECEIVE"; item; count |] -> Option.map (fun c -> Receive(item, c)) (parseCount count)
        | [| "RESERVE"; order; item; count |] -> Option.map (fun c -> Reserve(order, item, c)) (parseCount count)
        | [| "SHIP"; order |] -> Some(Ship order)
        | [| "CANCEL"; order |] -> Some(Cancel order)
        | [| "STOCK"; item |] -> Some(Stock item)
        | [| "UNDO" |] -> Some Undo
        | _ -> None

let private reservedOf (reservations: Map<string, Map<string, int>>) (item: string) : int =
    reservations
    |> Map.toSeq
    |> Seq.sumBy (fun (_, byItem) -> defaultArg (Map.tryFind item byItem) 0)

let private addReserved (reservations: Map<string, Map<string, int>>) (order: string) (item: string) (count: int) =
    let byItem = defaultArg (Map.tryFind order reservations) Map.empty
    let byItem = Map.add item ((defaultArg (Map.tryFind item byItem) 0) + count) byItem
    Map.add order byItem reservations

let private dropReserved (reservations: Map<string, Map<string, int>>) (order: string) (item: string) (count: int) =
    match Map.tryFind order reservations with
    | None -> reservations
    | Some byItem ->
        let left = defaultArg (Map.tryFind item byItem) 0 - count
        if left > 0 then
            Map.add order (Map.add item left byItem) reservations
        else
            let byItem = Map.remove item byItem
            if Map.isEmpty byItem then Map.remove order reservations
            else Map.add order byItem reservations

let private apply (state: State) (command: Command) : State * string =
    match command with
    | Receive(item, count) ->
        let stock = Map.add item ((defaultArg (Map.tryFind item state.Stock) 0) + count) state.Stock
        { state with Stock = stock; Log = Received(item, count) :: state.Log }, "OK"
    | Reserve(order, item, count) ->
        let owned = defaultArg (Map.tryFind item state.Stock) 0
        let free = owned - reservedOf state.Reservations item
        if count <= free then
            let reservations = addReserved state.Reservations order item count
            { state with Reservations = reservations; Log = Reserved(order, item, count) :: state.Log }, "OK"
        else
            state, sprintf "SHORT %d" free
    | Ship order ->
        match Map.tryFind order state.Reservations with
        | None -> state, "UNKNOWN"
        | Some byItem ->
            let pairs = Map.toList byItem
            let stock =
                List.fold
                    (fun stock (item, count) -> Map.add item ((defaultArg (Map.tryFind item stock) 0) - count) stock)
                    state.Stock pairs
            { state with
                Stock = stock
                Reservations = Map.remove order state.Reservations
                Log = Shipped(order, pairs) :: state.Log }, "OK"
    | Cancel order ->
        match Map.tryFind order state.Reservations with
        | None -> state, "UNKNOWN"
        | Some byItem ->
            let pairs = Map.toList byItem
            { state with
                Reservations = Map.remove order state.Reservations
                Log = Cancelled(order, pairs) :: state.Log }, "OK"
    | Stock item ->
        let owned = defaultArg (Map.tryFind item state.Stock) 0
        let free = owned - reservedOf state.Reservations item
        state, sprintf "%d %d" owned free
    | Undo ->
        match state.Log with
        | [] -> state, "NOTHING"
        | entry :: rest ->
            match entry with
            | Received(item, count) ->
                let stock = Map.add item ((defaultArg (Map.tryFind item state.Stock) 0) - count) state.Stock
                { state with Stock = stock; Log = rest }, "OK"
            | Reserved(order, item, count) ->
                { state with Reservations = dropReserved state.Reservations order item count; Log = rest }, "OK"
            | Shipped(order, pairs) ->
                let stock =
                    List.fold
                        (fun stock (item, count) -> Map.add item ((defaultArg (Map.tryFind item stock) 0) + count) stock)
                        state.Stock pairs
                let reservations =
                    List.fold (fun rs (item, count) -> addReserved rs order item count) state.Reservations pairs
                { state with Stock = stock; Reservations = reservations; Log = rest }, "OK"
            | Cancelled(order, pairs) ->
                let reservations =
                    List.fold (fun rs (item, count) -> addReserved rs order item count) state.Reservations pairs
                { state with Reservations = reservations; Log = rest }, "OK"

let run (lines: string list) : string list =
    let rec loop state remaining replies =
        match remaining with
        | [] -> List.rev replies
        | line :: tail ->
            match parseLine line with
            | None -> loop state tail ("INVALID" :: replies)
            | Some command ->
                let next, reply = apply state command
                loop next tail (reply :: replies)
    loop empty lines []

let () = ()
