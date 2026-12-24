module Solution

open System

type private Term =
    | Number of int
    | Reference of string

type private Content =
    | Constant of int
    | Formula of Term list

type private Sheet = Map<string, Content>

let private isDigit c = c >= '0' && c <= '9'

let private isDigits (text: string) =
    text.Length > 0 && text |> Seq.forall isDigit

let private tryParseInt (text: string) =
    match Int32.TryParse text with
    | true, value -> Some value
    | _ -> None

let private tryParseCell (text: string) =
    if text.Length = 2
       && text[0] >= 'A' && text[0] <= 'Z'
       && text[1] >= '1' && text[1] <= '9' then
        Some text
    else
        None

let private tryParseTerm (text: string) =
    match tryParseCell text with
    | Some cell -> Some(Reference cell)
    | None when isDigits text ->
        match tryParseInt text with
        | Some value -> Some(Number value)
        | None -> None
    | None -> None

let private tryParseContent (text: string) =
    let numberText =
        if text.Length > 0 && text[0] = '-' then text.Substring(1) else text

    if isDigits numberText then
        match tryParseInt text with
        | Some value -> Some(Constant value)
        | None -> None
    elif text.Length > 0 && text[0] = '=' then
        let terms =
            text.Substring(1).Split('+')
            |> Array.map tryParseTerm

        if terms |> Array.forall Option.isSome then
            terms
            |> Array.map Option.get
            |> Array.toList
            |> Formula
            |> Some
        else
            None
    else
        None

let private references content =
    match content with
    | Constant _ -> []
    | Formula terms ->
        terms
        |> List.choose (function Reference cell -> Some cell | Number _ -> None)

let private createsCycle sheet cell content =
    let rec reachesCell visited current =
        if current = cell then
            true
        elif Set.contains current visited then
            false
        else
            let visited = Set.add current visited
            match Map.tryFind current sheet with
            | Some formula ->
                references formula
                |> List.exists (reachesCell visited)
            | None -> false

    match content with
    | Constant _ -> false
    | Formula _ ->
        references content
        |> List.exists (reachesCell Set.empty)

let private evaluate sheet cell =
    let rec cellValue current =
        match Map.tryFind current sheet with
        | None -> 0
        | Some(Constant value) -> value
        | Some(Formula terms) ->
            terms
            |> List.sumBy (function
                | Number value -> value
                | Reference reference -> cellValue reference)

    cellValue cell

let private execute (sheet: Sheet) (line: string) =
    match line.Split(' ') with
    | [| "SET"; cell; content |] ->
        match tryParseCell cell, tryParseContent content with
        | Some cell, Some content ->
            if createsCycle sheet cell content then
                "CYCLE", sheet
            else
                "OK", Map.add cell content sheet
        | _ -> "INVALID", sheet
    | [| "GET"; cell |] ->
        match tryParseCell cell with
        | Some cell -> string (evaluate sheet cell), sheet
        | None -> "INVALID", sheet
    | _ -> "INVALID", sheet

let run (commands: string list) : string list =
    let rec loop sheet replies remaining =
        match remaining with
        | [] -> List.rev replies
        | command :: rest ->
            let reply, nextSheet = execute sheet command
            loop nextSheet (reply :: replies) rest

    loop Map.empty [] commands
