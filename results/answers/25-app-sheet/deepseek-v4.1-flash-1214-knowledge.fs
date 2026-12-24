module Solution

open System
open System.Collections.Generic

type private Term =
    | CellRef of int
    | Num of int

type private Content =
    | Number of int
    | Formula of Term list

let private cellIndex (s: string) =
    if s.Length = 2 then
        let c = s.[0]
        let d = s.[1]
        if c >= 'A' && c <= 'Z' && d >= '1' && d <= '9' then
            Some ((int c - int 'A') * 9 + (int d - int '1'))
        else
            None
    else
        None

let private parseUnsignedDigits (s: string) (start: int) =
    if start >= s.Length then
        None
    else
        let mutable acc = 0L
        let mutable ok = true
        let mutable i = start
        while i < s.Length && ok do
            let c = s.[i]
            if c < '0' || c > '9' then
                ok <- false
            else
                acc <- acc * 10L + int64 (int c - int '0')
                if acc > 2147483648L then
                    ok <- false
            i <- i + 1
        if ok then Some acc else None

let private parseNumber (s: string) =
    if String.IsNullOrEmpty s then
        None
    else
        let neg = s.[0] = '-'
        let start = if neg then 1 else 0
        match parseUnsignedDigits s start with
        | None -> None
        | Some v ->
            let signed = if neg then -v else v
            if signed >= int64 Int32.MinValue && signed <= int64 Int32.MaxValue then
                Some (int signed)
            else
                None

let private parseUnsignedNumber (s: string) =
    match parseUnsignedDigits s 0 with
    | Some v when v <= int64 Int32.MaxValue -> Some (int v)
    | _ -> None

let private parseFormula (s: string) =
    if String.IsNullOrEmpty s || s.[0] <> '=' then
        None
    else
        let body = s.Substring(1)
        if body.Length = 0 then
            None
        else
            let parts = body.Split([| '+' |])
            let mutable terms = []
            let mutable ok = true
            for p in parts do
                if ok then
                    if p.Length = 0 then
                        ok <- false
                    else
                        match cellIndex p with
                        | Some idx -> terms <- CellRef idx :: terms
                        | None ->
                            match parseUnsignedNumber p with
                            | Some n -> terms <- Num n :: terms
                            | None -> ok <- false
            if ok then Some (List.rev terms) else None

let private parseContent (s: string) =
    if String.IsNullOrEmpty s then
        None
    elif s.[0] = '=' then
        match parseFormula s with
        | Some terms -> Some (Formula terms)
        | None -> None
    else
        match parseNumber s with
        | Some n -> Some (Number n)
        | None -> None

let rec private evalCell (sheet: Dictionary<int, Content>) (memo: Dictionary<int, int>) (idx: int) =
    if memo.ContainsKey idx then
        memo.[idx]
    else
        if not (sheet.ContainsKey idx) then
            memo.[idx] <- 0
            0
        else
            match sheet.[idx] with
            | Number n ->
                memo.[idx] <- n
                n
            | Formula terms ->
                let mutable total = 0
                for term in terms do
                    match term with
                    | Num n -> total <- total + n
                    | CellRef i -> total <- total + evalCell sheet memo i
                memo.[idx] <- total
                total

let private getValue (sheet: Dictionary<int, Content>) (idx: int) =
    let memo = Dictionary<int, int>()
    evalCell sheet memo idx

let private wouldCycle (sheet: Dictionary<int, Content>) (target: int) (newContent: Content) =
    match newContent with
    | Number _ -> false
    | Formula terms ->
        let refs = terms |> List.choose (function CellRef i -> Some i | Num _ -> None)
        let visited = HashSet<int>()
        let rec reachesTarget (idx: int) =
            if idx = target then
                true
            elif visited.Contains idx then
                false
            else
                visited.Add idx |> ignore
                if not (sheet.ContainsKey idx) then
                    false
                else
                    match sheet.[idx] with
                    | Formula ts ->
                        ts |> List.exists (function
                            | CellRef i -> reachesTarget i
                            | Num _ -> false)
                    | _ -> false
        refs |> List.exists reachesTarget

let private handleLine (sheet: Dictionary<int, Content>) (line: string) =
    if isNull line then
        "INVALID"
    else
        let tokens = line.Split([| ' ' |])
        if tokens |> Array.exists (fun t -> t.Length = 0) then
            "INVALID"
        else
            match tokens with
            | [| "GET"; cell |] ->
                match cellIndex cell with
                | Some idx -> string (getValue sheet idx)
                | None -> "INVALID"
            | [| "SET"; cell; content |] ->
                match cellIndex cell, parseContent content with
                | Some idx, Some c ->
                    if wouldCycle sheet idx c then
                        "CYCLE"
                    else
                        sheet.[idx] <- c
                        "OK"
                | _ -> "INVALID"
            | _ -> "INVALID"

let run (lines: string list) : string list =
    let sheet = Dictionary<int, Content>()
    lines |> List.map (handleLine sheet)
