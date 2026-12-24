module Solution

type Action =
    | Receive of string * int
    | Reserve of string * string * int
    | Ship of string * (string * int) list
    | Cancel of string * (string * int) list

type State =
    { Stock: Map<string, int>
      Reservations: Map<string, (string * int) list> }

let emptyState : State =
    { Stock = Map.empty; Reservations = Map.empty }

let reservedForItem (state: State) (item: string) : int =
    state.Reservations
    |> Map.toSeq
    |> Seq.sumBy (fun (_, entries) ->
        entries
        |> List.sumBy (fun (i, c) -> if i = item then c else 0))

let freeCount (state: State) (item: string) : int =
    let total = Map.tryFind item state.Stock |> Option.defaultValue 0
    total - reservedForItem state item

let addStock (state: State) (item: string) (delta: int) : State =
    let total = Map.tryFind item state.Stock |> Option.defaultValue 0
    let newTotal = total + delta
    if newTotal = 0 then
        { state with Stock = Map.remove item state.Stock }
    else
        { state with Stock = Map.add item newTotal state.Stock }

let removeOneReservation (state: State) (order: string) (item: string) (count: int) : State =
    match Map.tryFind order state.Reservations with
    | None -> state
    | Some entries ->
        let rec removeFirst (xs: (string * int) list) : (string * int) list option =
            match xs with
            | [] -> None
            | (i, c) :: rest ->
                if i = item && c = count then Some rest
                else
                    match removeFirst rest with
                    | None -> None
                    | Some rest' -> Some ((i, c) :: rest')
        match removeFirst entries with
        | None -> state
        | Some rest ->
            if List.isEmpty rest then
                { state with Reservations = Map.remove order state.Reservations }
            else
                { state with Reservations = Map.add order rest state.Reservations }

let undoAction (state: State) (action: Action) : State =
    match action with
    | Receive (item, count) -> addStock state item (-count)
    | Reserve (order, item, count) -> removeOneReservation state order item count
    | Ship (order, entries) ->
        let state' =
            entries
            |> List.fold (fun s (item, count) -> addStock s item count) state
        { state' with Reservations = Map.add order entries state'.Reservations }
    | Cancel (order, entries) ->
        { state with Reservations = Map.add order entries state.Reservations }

let parseCount (token: string) : int option =
    if String.isNullOrEmpty token then
        None
    elif token |> Seq.forall System.Char.IsDigit then
        match System.Int32.TryParse token with
        | true, value when value > 0 -> Some value
        | _ -> None
    else
        None

let run (lines: string list) : string list =
    let rec loop (state: State) (history: Action list) (replies: string list) (remaining: string list) : string list =
        match remaining with
        | [] -> List.rev replies
        | line :: rest ->
            let tokens = line.Split(' ')
            let validTokens = tokens |> Array.forall (fun t -> t <> "")
            if not validTokens then
                loop state history ("INVALID" :: replies) rest
            else
                match tokens with
                | [| "RECEIVE"; item; countToken |] ->
                    match parseCount countToken with
                    | None -> loop state history ("INVALID" :: replies) rest
                    | Some count ->
                        loop (addStock state item count) (Receive (item, count) :: history) ("OK" :: replies) rest
                | [| "RESERVE"; order; item; countToken |] ->
                    match parseCount countToken with
                    | None -> loop state history ("INVALID" :: replies) rest
                    | Some count ->
                        let free = freeCount state item
                        if free < count then
                            loop state history (sprintf "SHORT %d" free :: replies) rest
                        else
                            let entries = Map.tryFind order state.Reservations |> Option.defaultValue []
                            let newState = { state with Reservations = Map.add order (entries @ [(item, count)]) state.Reservations }
                            loop newState (Reserve (order, item, count) :: history) ("OK" :: replies) rest
                | [| "SHIP"; order |] ->
                    match Map.tryFind order state.Reservations with
                    | None -> loop state history ("UNKNOWN" :: replies) rest
                    | Some entries ->
                        let state' =
                            entries
                            |> List.fold (fun s (item, count) -> addStock s item (-count)) state
                        let state'' = { state' with Reservations = Map.remove order state'.Reservations }
                        loop state'' (Ship (order, entries) :: history) ("OK" :: replies) rest
                | [| "CANCEL"; order |] ->
                    match Map.tryFind order state.Reservations with
                    | None -> loop state history ("UNKNOWN" :: replies) rest
                    | Some entries ->
                        let state' = { state with Reservations = Map.remove order state.Reservations }
                        loop state' (Cancel (order, entries) :: history) ("OK" :: replies) rest
                | [| "STOCK"; item |] ->
                    let total = Map.tryFind item state.Stock |> Option.defaultValue 0
                    let free = freeCount state item
                    loop state history (sprintf "%d %d" total free :: replies) rest
                | [| "UNDO" |] ->
                    match history with
                    | [] -> loop state history ("NOTHING" :: replies) rest
                    | action :: history' ->
                        loop (undoAction state action) history' ("OK" :: replies) rest
                | _ -> loop state history ("INVALID" :: replies) rest
    loop emptyState [] [] lines
