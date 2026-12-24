module Solution

open System

type private Term =
    | LiteralTerm of int
    | CellTerm of int

type private Content =
    | Literal of int
    | Formula of Term list

let private cellCount = 26 * 9

let private parseCell (s: string) =
    if s.Length = 2 then
        let column = s.[0]
        let row = s.[1]

        if column >= 'A' && column <= 'Z' && row >= '1' && row <= '9' then
            Some((int column - int 'A') * 9 + (int row - int '1'))
        else
            None
    else
        None

let private allDigitsFrom (startIndex: int) (s: string) =
    if s.Length <= startIndex then
        false
    else
        let mutable okay = true
        let mutable i = startIndex

        while okay && i < s.Length do
            let c = s.[i]

            if c < '0' || c > '9' then
                okay <- false

            i <- i + 1

        okay

let private parseSignedNumber (s: string) =
    if String.IsNullOrEmpty s then
        None
    else
        let startIndex = if s.[0] = '-' then 1 else 0

        if allDigitsFrom startIndex s then
            let mutable value = 0

            if Int32.TryParse(s, &value) then
                Some value
            else
                None
        else
            None

let private parseUnsignedNumber (s: string) =
    if allDigitsFrom 0 s then
        let mutable value = 0

        if Int32.TryParse(s, &value) then
            Some value
        else
            None
    else
        None

let private parseTerm (s: string) =
    match parseCell s with
    | Some cell -> Some(CellTerm cell)
    | None ->
        match parseUnsignedNumber s with
        | Some value -> Some(LiteralTerm value)
        | None -> None

let private parseContent (s: string) =
    if s.Length > 0 && s.[0] = '=' then
        let body = s.Substring(1)

        if body.Length = 0 then
            None
        else
            let parts = body.Split([| '+' |], StringSplitOptions.None)
            let rec loop index acc =
                if index = parts.Length then
                    Some(Formula(List.rev acc))
                else
                    match parseTerm parts.[index] with
                    | Some term -> loop (index + 1) (term :: acc)
                    | None -> None

            loop 0 []
    else
        match parseSignedNumber s with
        | Some value -> Some(Literal value)
        | None -> None

let private createsCycle (cells: Content option array) (target: int) (terms: Term list) =
    let rec reaches (cell: int) (visited: Set<int>) =
        if cell = target then
            true
        elif Set.contains cell visited then
            false
        else
            let visited = Set.add cell visited

            match cells.[cell] with
            | Some(Formula innerTerms) ->
                innerTerms
                |> List.exists (function
                    | LiteralTerm _ -> false
                    | CellTerm dependency -> reaches dependency visited)
            | _ -> false

    terms
    |> List.exists (function
        | LiteralTerm _ -> false
        | CellTerm dependency -> reaches dependency Set.empty)

let private evaluateCell (cells: Content option array) (cell: int) =
    let memo = Array.create cellCount None

    let rec evaluate id =
        match memo.[id] with
        | Some value -> value
        | None ->
            let value =
                match cells.[id] with
                | None -> 0
                | Some(Literal n) -> n
                | Some(Formula terms) ->
                    let mutable total = 0

                    for term in terms do
                        match term with
                        | LiteralTerm n -> total <- total + n
                        | CellTerm dependency -> total <- total + evaluate dependency

                    total

            memo.[id] <- Some value
            value

    evaluate cell

let run (lines: string list) : string list =
    let cells = Array.create cellCount None

    let handleLine (line: string) =
        let parts = line.Split([| ' ' |], StringSplitOptions.None)

        if parts |> Array.exists (fun part -> part.Length = 0) then
            "INVALID"
        else
            match parts with
            | [| "GET"; cellText |] ->
                match parseCell cellText with
                | Some cell -> string (evaluateCell cells cell)
                | None -> "INVALID"
            | [| "SET"; cellText; contentText |] ->
                match parseCell cellText, parseContent contentText with
                | Some cell, Some content ->
                    match content with
                    | Literal _ ->
                        cells.[cell] <- Some content
                        "OK"
                    | Formula terms ->
                        if createsCycle cells cell terms then
                            "CYCLE"
                        else
                            cells.[cell] <- Some content
                            "OK"
                | _ -> "INVALID"
            | _ -> "INVALID"

    lines |> List.map handleLine
