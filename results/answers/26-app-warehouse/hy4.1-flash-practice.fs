module Solution

open System

type private ItemState =
    { Total: int64
      Reserved: int64 }

type private UndoEntry =
    | Received of item: string * count: int64
    | Reserved of order: string * item: string * count: int64
    | Shipped of order: string * reservations: Map<string, int64>
    | Cancelled of order: string * reservations: Map<string, int64>

type private State =
    { Items: Map<string, ItemState>
      Orders: Map<string, Map<string, int64>>
      History: UndoEntry list }

let private emptyItem = { Total = 0L; Reserved = 0L }

let private emptyState: State =
    { Items = Map.empty
      Orders = Map.empty
      History = [] }

let private getItem item items =
    Map.tryFind item items |> Option.defaultValue emptyItem

let private putItem item value items =
    if value.Total = 0L && value.Reserved = 0L then
        Map.remove item items
    else
        Map.add item value items

let private foldItems
    (change: ItemState -> int64 -> ItemState)
    (items: Map<string, ItemState>)
    (amounts: Map<string, int64>)
    =
    Map.fold
        (fun acc item count ->
            let current = getItem item acc
            putItem item (change current count) acc)
        items
        amounts

let private isAsciiDigit (c: char) = c >= '0' && c <= '9'

let private parseCount (text: string) : int64 option =
    let maxCount = int64 Int32.MaxValue

    let rec loop index acc =
        if acc > maxCount then
            None
        elif index = text.Length then
            if acc > 0L then Some acc else None
        else
            let c = text.[index]
            if not (isAsciiDigit c) then
                None
            else
                let digit = int64 (int c - int '0')
                loop (index + 1) (acc * 10L + digit)

    if text.Length = 0 then None else loop 0 0L

let private tokenize (line: string) : string[] option =
    if isNull line then
        None
    else
        let parts = line.Split(' ')
        if parts |> Array.forall (fun part -> part.Length > 0) then Some parts else None

let private receive (state: State) (item: string) (count: int64) =
    let current = getItem item state.Items
    let updated = { current with Total = current.Total + count }
    let next =
        { state with
            Items = putItem item updated state.Items
            History = Received(item, count) :: state.History }
    next, "OK"

let private reserve (state: State) (order: string) (item: string) (count: int64) =
    let current = getItem item state.Items
    let free = current.Total - current.Reserved

    if count > free then
        state, sprintf "SHORT %d" free
    else
        let updated = { current with Reserved = current.Reserved + count }
        let orderItems =
            state.Orders
            |> Map.tryFind order
            |> Option.defaultValue Map.empty
            |> Map.change item (fun existing -> Some (defaultArg existing 0L + count))

        let next =
            { state with
                Items = putItem item updated state.Items
                Orders = Map.add order orderItems state.Orders
                History = Reserved(order, item, count) :: state.History }
        next, "OK"

let private ship (state: State) (order: string) =
    match Map.tryFind order state.Orders with
    | Some reservations when not (Map.isEmpty reservations) ->
        let items' =
            foldItems
                (fun current count ->
                    { Total = current.Total - count
                      Reserved = current.Reserved - count })
                state.Items
                reservations

        let next =
            { state with
                Items = items'
                Orders = Map.remove order state.Orders
                History = Shipped(order, reservations) :: state.History }
        next, "OK"
    | _ -> state, "UNKNOWN"

let private cancel (state: State) (order: string) =
    match Map.tryFind order state.Orders with
    | Some reservations when not (Map.isEmpty reservations) ->
        let items' =
            foldItems
                (fun current count -> { current with Reserved = current.Reserved - count })
                state.Items
                reservations

        let next =
            { state with
                Items = items'
                Orders = Map.remove order state.Orders
                History = Cancelled(order, reservations) :: state.History }
        next, "OK"
    | _ -> state, "UNKNOWN"

let private undo (state: State) =
    match state.History with
    | [] -> state, "NOTHING"
    | last :: earlier ->
        match last with
        | Received(item, count) ->
            let current = getItem item state.Items
            let updated = { current with Total = current.Total - count }
            let next =
                { state with
                    Items = putItem item updated state.Items
                    History = earlier }
            next, "OK"

        | Reserved(order, item, count) ->
            let current = getItem item state.Items
            let updated = { current with Reserved = current.Reserved - count }
            let orderItems = Map.find order state.Orders
            let remaining = Map.find item orderItems - count

            let orderItems' =
                if remaining = 0L then
                    Map.remove item orderItems
                else
                    Map.add item remaining orderItems

            let orders' =
                if Map.isEmpty orderItems' then
                    Map.remove order state.Orders
                else
                    Map.add order orderItems' state.Orders

            let next =
                { state with
                    Items = putItem item updated state.Items
                    Orders = orders'
                    History = earlier }
            next, "OK"

        | Shipped(order, reservations) ->
            let items' =
                foldItems
                    (fun current count ->
                        { Total = current.Total + count
                          Reserved = current.Reserved + count })
                    state.Items
                    reservations

            let next =
                { state with
                    Items = items'
                    Orders = Map.add order reservations state.Orders
                    History = earlier }
            next, "OK"

        | Cancelled(order, reservations) ->
            let items' =
                foldItems
                    (fun current count ->
                        { current with Reserved = current.Reserved + count })
                    state.Items
                    reservations

            let next =
                { state with
                    Items = items'
                    Orders = Map.add order reservations state.Orders
                    History = earlier }
            next, "OK"

let private step (state: State) (line: string) : State * string =
    match tokenize line with
    | None -> state, "INVALID"
    | Some parts ->
        match parts with
        | [| "RECEIVE"; item; countText |] ->
            match parseCount countText with
            | Some count -> receive state item count
            | None -> state, "INVALID"

        | [| "RESERVE"; order; item; countText |] ->
            match parseCount countText with
            | Some count -> reserve state order item count
            | None -> state, "INVALID"

        | [| "SHIP"; order |] -> ship state order
        | [| "CANCEL"; order |] -> cancel state order

        | [| "STOCK"; item |] ->
            let current = getItem item state.Items
            let free = current.Total - current.Reserved
            state, sprintf "%d %d" current.Total free

        | [| "UNDO" |] -> undo state
        | _ -> state, "INVALID"

let run (lines: string list) : string list =
    let _, replies =
        List.fold
            (fun (state, acc) line ->
                let next, reply = step state line
                next, reply :: acc)
            (emptyState, [])
            lines
    List.rev replies
