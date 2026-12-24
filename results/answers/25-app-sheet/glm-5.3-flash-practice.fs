module Solution

open System

type Cell = { Col: char; Row: int }

type Content =
    | Number of int
    | Formula of Term list

and Term =
    | Num of int
    | Ref of Cell

type Sheet = Map<Cell, Content>

let parseCell (s: string) =
    if s.Length = 2 && s[0] >= 'A' && s[0] <= 'Z' && s[1] >= '1' && s[1] <= '9' then
        Some { Col = s[0]; Row = int s[1] - int '0' }
    else
        None

let parseNumber (s: string) =
    let body = if s.StartsWith "-" then s.Substring 1 else s
    if body.Length > 0 && String.forall Char.IsDigit body then
        match Int32.TryParse s with
        | true, n -> Some n
        | _ -> None
    else
        None

let parseFormula (s: string) =
    if s.StartsWith "=" then
        let terms = (s.Substring 1).Split '+' |> Array.toList
        if terms.IsEmpty then None
        else
            terms
            |> List.fold
                (fun acc t ->
                    match acc with
                    | None -> None
                    | Some ts ->
                        match parseCell t with
                        | Some c -> Some (Ref c :: ts)
                        | None ->
                            match parseNumber t with
                            | Some n when not (t.Contains "-") -> Some (Num n :: ts)
                            | None -> None)
                (Some [])
            |> Option.map List.rev
    else
        None

let parseContent (s: string) =
    match parseNumber s with
    | Some n -> Some (Number n)
    | None -> parseFormula s |> Option.map Formula

let rec value (sheet: Sheet) (cell: Cell) : int =
    match Map.tryFind cell sheet with
    | None -> 0
    | Some (Number n) -> n
    | Some (Formula terms) ->
        terms
        |> List.sumBy (fun t ->
            match t with
            | Num n -> n
            | Ref c -> if c = cell then 0 else value sheet c)

let dependsOn (sheet: Sheet) (cell: Cell) (target: Cell) : bool =
    let rec visit (seen: Set<Cell>) (c: Cell) =
        if Set.contains c seen then false
        else if c = target then true
        else
            match Map.tryFind c sheet with
            | Some (Formula terms) ->
                terms
                |> List.fold
                    (fun s t ->
                        match t with
                        | Ref c -> s || visit (Set.add c seen) c
                        | Num _ -> s)
                    false
            | _ -> false
    visit Set.empty cell

let run (lines: string list) : string list =
    let step (sheet: Sheet) (line: string) =
        let parts = line.Split ' '
        match Array.toList parts with
        | [ "SET"; cellStr; contentStr ] ->
            match parseCell cellStr, parseContent contentStr with
            | Some cell, Some content ->
                let newSheet = Map.add cell content sheet
                let selfDepends =
                    match content with
                    | Formula terms -> terms |> List.exists (function Ref t -> dependsOn newSheet t cell | Num _ -> false)
                    | Number _ -> false
                if selfDepends then (sheet, "CYCLE")
                else (newSheet, "OK")
            | _ -> (sheet, "INVALID")
        | [ "GET"; cellStr ] ->
            match parseCell cellStr with
            | Some cell -> (sheet, string (value sheet cell))
            | None -> (sheet, "INVALID")
        | _ -> (sheet, "INVALID")

    let rec go sheet lines acc =
        match lines with
        | [] -> List.rev acc
        | line :: rest ->
            let sheet', reply = step sheet line
            go sheet' rest (reply :: acc)

    go Map.empty lines []
