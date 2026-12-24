module Solution

type State =
    { Stock: Map<string, int>
      Reserved: Map<string, Map<string, int>> }

let empty =
    { Stock = Map.empty
      Reserved = Map.empty }

let freeOf state item =
    match Map.tryFind item state.Stock with
    | Some total ->
        let reserved =
            state.Reserved
            |> Map.toSeq
            |> Seq.sumBy (fun (_, m) -> defaultArg (Map.tryFind item m) 0)
        total - reserved
    | None -> 0

let isCount (s: string) =
    s.Length > 0 && s |> Seq.forall System.Char.IsDigit

let parseCount (s: string) =
    match System.Int32.TryParse s with
    | true, n when n > 0 -> Some n
    | _ -> None

let addItem item n state =
    let total = defaultArg (Map.tryFind item state.Stock) 0
    { state with Stock = Map.add item (total + n) state.Stock }

let removeItem item n state =
    let total = defaultArg (Map.tryFind item state.Stock) 0
    { state with Stock = Map.add item (total - n) state.Stock }

let reserveItem order item n state =
    let m = defaultArg (Map.tryFind order state.Reserved) Map.empty
    let cur = defaultArg (Map.tryFind item m) 0
    { state with Reserved = Map.add order (Map.add item (cur + n) m) state.Reserved }

let releaseItem order item n state =
    let m = defaultArg (Map.tryFind order state.Reserved) Map.empty
    let cur = defaultArg (Map.tryFind item m) 0
    let m' = if cur - n = 0 then Map.remove item m else Map.add item (cur - n) m
    let r' = if Map.isEmpty m' then Map.remove order state.Reserved else Map.add order m' state.Reserved
    { state with Reserved = r' }

let execute (tokens: string list) (state: State) : string * State option =
    match tokens with
    | [ "RECEIVE"; item; c ] when isCount c ->
        match parseCount c with
        | Some n -> "OK", Some (addItem item n state)
        | None -> "INVALID", None
    | [ "RESERVE"; order; item; c ] when isCount c ->
        match parseCount c with
        | Some n ->
            let free = freeOf state item
            if free >= n then "OK", Some (reserveItem order item n state)
            else "SHORT " + string free, None
        | None -> "INVALID", None
    | [ "SHIP"; order ] ->
        match Map.tryFind order state.Reserved with
        | Some m ->
            let s' = m |> Map.fold (fun s item n -> removeItem item n s) state
            "OK", Some { s' with Reserved = Map.remove order s'.Reserved }
        | None -> "UNKNOWN", None
    | [ "CANCEL"; order ] ->
        match Map.tryFind order state.Reserved with
        | Some m ->
            let s' = m |> Map.fold (fun s item n -> releaseItem order item n s) state
            "OK", Some s'
        | None -> "UNKNOWN", None
    | [ "STOCK"; item ] ->
        let total = defaultArg (Map.tryFind item state.Stock) 0
        string total + " " + string (freeOf state item), None
    | [ "UNDO" ] -> "OK", None // handled specially
    | _ -> "INVALID", None

let run (lines: string list) : string list =
    let step ((state: State), (history: State list), (acc: string list)) (line: string) =
        let tokens = line.Split(' ') |> List.ofArray
        if tokens = [ "UNDO" ] then
            match history with
            | prev :: rest -> (prev, rest, "OK" :: acc)
            | [] -> (state, history, "NOTHING" :: acc)
        else
            match execute tokens state with
            | reply, Some s' -> (s', state :: history, reply :: acc)
            | reply, None -> (state, history, reply :: acc)
    let _, _, acc = List.fold step (empty, [], []) lines
    List.rev acc
