module Solution

open System

type private State =
    { Stock: Map<string, int>
      Free: Map<string, int>
      Reservations: Map<string, Map<string, int>> }

let private emptyState =
    { Stock = Map.empty
      Free = Map.empty
      Reservations = Map.empty }

let private addToMap key amount map =
    map
    |> Map.change key (fun existing ->
        match existing with
        | Some value -> Some (value + amount)
        | None -> Some amount)

let private tryPositiveCount (text: string) =
    if text.Length > 0 && (text |> Seq.forall (fun c -> c >= '0' && c <= '9')) then
        match Int32.TryParse text with
        | true, value when value > 0 -> Some value
        | _ -> None
    else
        None

let run (lines: string list) : string list =
    let rec loop remaining state history replies =
        match remaining with
        | [] -> List.rev replies
        | line :: rest ->
            let tokens = if isNull line then [||] else line.Split(' ')

            if tokens.Length = 0 || tokens |> Array.exists (fun token -> token.Length = 0) then
                loop rest state history ("INVALID" :: replies)
            else
                match tokens with
                | [| "RECEIVE"; item; countText |] ->
                    match tryPositiveCount countText with
                    | Some count ->
                        let next =
                            { state with
                                Stock = addToMap item count state.Stock
                                Free = addToMap item count state.Free }
                        loop rest next (state :: history) ("OK" :: replies)
                    | None ->
                        loop rest state history ("INVALID" :: replies)

                | [| "RESERVE"; order; item; countText |] ->
                    match tryPositiveCount countText with
                    | Some count ->
                        let free =
                            state.Free
                            |> Map.tryFind item
                            |> Option.defaultValue 0

                        if free < count then
                            loop rest state history (("SHORT " + string free) :: replies)
                        else
                            let orderItems =
                                state.Reservations
                                |> Map.tryFind order
                                |> Option.defaultValue Map.empty

                            let next =
                                { state with
                                    Free = Map.add item (free - count) state.Free
                                    Reservations =
                                        Map.add order (addToMap item count orderItems) state.Reservations }
                            loop rest next (state :: history) ("OK" :: replies)
                    | None ->
                        loop rest state history ("INVALID" :: replies)

                | [| "SHIP"; order |] ->
                    match Map.tryFind order state.Reservations with
                    | None ->
                        loop rest state history ("UNKNOWN" :: replies)
                    | Some orderItems ->
                        let stock =
                            orderItems
                            |> Map.fold (fun acc item count ->
                                Map.add item (Map.find item acc - count) acc) state.Stock

                        let next =
                            { state with
                                Stock = stock
                                Reservations = Map.remove order state.Reservations }
                        loop rest next (state :: history) ("OK" :: replies)

                | [| "CANCEL"; order |] ->
                    match Map.tryFind order state.Reservations with
                    | None ->
                        loop rest state history ("UNKNOWN" :: replies)
                    | Some orderItems ->
                        let free =
                            orderItems
                            |> Map.fold (fun acc item count -> addToMap item count acc) state.Free

                        let next =
                            { state with
                                Free = free
                                Reservations = Map.remove order state.Reservations }
                        loop rest next (state :: history) ("OK" :: replies)

                | [| "STOCK"; item |] ->
                    let total =
                        state.Stock
                        |> Map.tryFind item
                        |> Option.defaultValue 0
                    let free =
                        state.Free
                        |> Map.tryFind item
                        |> Option.defaultValue 0
                    let reply = string total + " " + string free
                    loop rest state history (reply :: replies)

                | [| "UNDO" |] ->
                    match history with
                    | previous :: earlier ->
                        loop rest previous earlier ("OK" :: replies)
                    | [] ->
                        loop rest state history ("NOTHING" :: replies)

                | _ ->
                    loop rest state history ("INVALID" :: replies)

    loop lines emptyState [] []
