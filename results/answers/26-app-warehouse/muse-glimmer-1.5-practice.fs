module Solution

open System

type State = {
    Stock: Map<string, int>
    Reservations: Map<string, Map<string, int>>
}

let emptyState = { Stock = Map.empty; Reservations = Map.empty }

let parseCount (s: string) : int option =
    if s.Length = 0 then None
    elif s |> Seq.forall (fun c -> c >= '0' && c <= '9') then
        match System.Int32.TryParse(s) with
        | true, v when v > 0 -> Some v
        | _ -> None
    else None

let run (lines: string list) : string list =
    let rec loop state history lines acc =
        match lines with
        | [] -> List.rev acc
        | line :: rest ->
            // validate tokenization: exactly one space, no leading/trailing/double
            let invalid = "INVALID"
            if String.IsNullOrEmpty(line) || line.StartsWith(" ") || line.EndsWith(" ") || line.Contains("  ") then
                loop state history rest (invalid :: acc)
            else
                let tokens = line.Split(' ')
                if tokens |> Array.exists (String.IsNullOrEmpty) then
                    loop state history rest (invalid :: acc)
                else
                    match tokens with
                    | [| "RECEIVE"; item; cntStr |] ->
                        match parseCount cntStr with
                        | None -> loop state history rest (invalid :: acc)
                        | Some cnt ->
                            let newStock = Map.change item (fun o -> Some ((defaultArg o 0) + cnt)) state.Stock
                            loop { state with Stock = newStock } (state :: history) rest ("OK" :: acc)
                    | [| "RESERVE"; order; item; cntStr |] ->
                        match parseCount cntStr with
                        | None -> loop state history rest (invalid :: acc)
                        | Some cnt ->
                            let total = Map.tryFind item state.Stock |> Option.defaultValue 0
                            let reservedForItem =
                                state.Reservations
                                |> Map.tryFind order
                                |> Option.bind (Map.tryFind item)
                                |> Option.defaultValue 0
                            let reservedTotal =
                                state.Reservations
                                |> Map.toSeq
                                |> Seq.sumBy (fun (_, m) -> Map.tryFind item m |> Option.defaultValue 0)
                            let free = total - reservedTotal
                            if cnt > free then
                                loop state history rest (sprintf "SHORT %d" free :: acc)
                            else
                                let orderMap = Map.tryFind order state.Reservations |> Option.defaultValue Map.empty
                                let newOrderMap = Map.change item (fun o -> Some ((defaultArg o 0) + cnt)) orderMap
                                let newRes = Map.add order newOrderMap state.Reservations
                                loop { state with Reservations = newRes } (state :: history) rest ("OK" :: acc)
                    | [| "SHIP"; order |] ->
                        match Map.tryFind order state.Reservations with
                        | None -> loop state history rest ("UNKNOWN" :: acc)
                        | Some orderMap ->
                            let newStock =
                                orderMap |> Map.fold (fun st item cnt ->
                                    let cur = Map.tryFind item st |> Option.defaultValue 0
                                    Map.add item (cur - cnt) st) state.Stock
                            let newRes = Map.remove order state.Reservations
                            loop { Stock = newStock; Reservations = newRes } (state :: history) rest ("OK" :: acc)
                    | [| "CANCEL"; order |] ->
                        match Map.tryFind order state.Reservations with
                        | None -> loop state history rest ("UNKNOWN" :: acc)
                        | Some _ ->
                            let newRes = Map.remove order state.Reservations
                            loop { state with Reservations = newRes } (state :: history) rest ("OK" :: acc)
                    | [| "STOCK"; item |] ->
                        let total = Map.tryFind item state.Stock |> Option.defaultValue 0
                        let reservedTotal =
                            state.Reservations
                            |> Map.toSeq
                            |> Seq.sumBy (fun (_, m) -> Map.tryFind item m |> Option.defaultValue 0)
                        loop state history rest (sprintf "%d %d" total (total - reservedTotal) :: acc)
                    | [| "UNDO" |] ->
                        match history with
                        | [] -> loop state history rest ("NOTHING" :: acc)
                        | prev :: hist -> loop prev hist rest ("OK" :: acc)
                    | _ -> loop state history rest (invalid :: acc)
    loop emptyState [] lines []
