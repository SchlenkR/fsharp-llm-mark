module Solution

type State =
    { Stock: Map<string, int>
      ReservedByItem: Map<string, int>
      Orders: Map<string, Map<string, int>> }

let empty =
    { Stock = Map.empty
      ReservedByItem = Map.empty
      Orders = Map.empty }

let isCount (s: string) =
    s.Length > 0 && Seq.forall System.Char.IsDigit s
    && (s.Length = 1 || s.[0] <> '0')
    && System.Int32.TryParse s |> fst
    && (let v = System.Int32.Parse s in v > 0)

let totalReservedFor item (st: State) =
    st.ReservedByItem |> Map.tryFind item |> Option.defaultValue 0

let addItem m k n =
    m |> Map.change k (function Some v -> Some (v + n) | None -> Some n)

let removeItem m k n =
    m |> Map.change k (function
        | Some v -> if v - n = 0 then None else Some (v - n)
        | None -> None)

let receive item count (st: State) =
    { st with Stock = st.Stock |> addItem item count }

let reserve order item count (st: State) =
    let free = (st.Stock |> Map.tryFind item |> Option.defaultValue 0) - totalReservedFor item st
    if count > free then None
    else
        let orders =
            st.Orders
            |> Map.change order (function
                | Some m -> Some (m |> addItem item count)
                | None -> Some (Map.add item count Map.empty))
        Some { st with Orders = orders
                       ReservedByItem = st.ReservedByItem |> addItem item count }

let ship order (st: State) =
    match st.Orders |> Map.tryFind order with
    | None -> None
    | Some m ->
        let stock = Map.fold (fun acc item n -> acc |> removeItem item n) st.Stock m
        let res = Map.fold (fun acc item n -> acc |> removeItem item n) st.ReservedByItem m
        Some { st with Stock = stock; ReservedByItem = res; Orders = st.Orders |> Map.remove order }

let cancel order (st: State) =
    match st.Orders |> Map.tryFind order with
    | None -> None
    | Some m ->
        let res = Map.fold (fun acc item n -> acc |> removeItem item n) st.ReservedByItem m
        Some { st with ReservedByItem = res; Orders = st.Orders |> Map.remove order }

let run (lines: string list) : string list =
    let step (st, undo, replies) (line: string) =
        let tokens = line.Split(' ') |> Array.toList
        let push st' = (st', st :: undo)
        match tokens with
        | [ "RECEIVE"; item; c ] when isCount c ->
            let n = System.Int32.Parse c
            push (receive item n st) |> fun (s, u) -> (s, u, "OK" :: replies)
        | [ "RESERVE"; order; item; c ] when isCount c ->
            let n = System.Int32.Parse c
            match reserve order item n st with
            | Some s -> push s |> fun (s', u) -> (s', u, "OK" :: replies)
            | None -> (st, undo, ("SHORT " + string (max 0 ((st.Stock |> Map.tryFind item |> Option.defaultValue 0) - totalReservedFor item st))) :: replies)
        | [ "SHIP"; order ] ->
            match ship order st with
            | Some s -> push s |> fun (s', u) -> (s', u, "OK" :: replies)
            | None -> (st, undo, "UNKNOWN" :: replies)
        | [ "CANCEL"; order ] ->
            match cancel order st with
            | Some s -> push s |> fun (s', u) -> (s', u, "OK" :: replies)
            | None -> (st, undo, "UNKNOWN" :: replies)
        | [ "STOCK"; item ] ->
            let total = st.Stock |> Map.tryFind item |> Option.defaultValue 0
            let free = total - totalReservedFor item st
            (st, undo, (string total + " " + string free) :: replies)
        | [ "UNDO" ] ->
            match undo with
            | prev :: rest -> (prev, rest, "OK" :: replies)
            | [] -> (st, undo, "NOTHING" :: replies)
        | _ -> (st, undo, "INVALID" :: replies)

    let (_, _, replies) = List.fold step (empty, [], []) lines
    List.rev replies
