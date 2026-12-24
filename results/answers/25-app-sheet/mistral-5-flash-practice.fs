module Solution

open System

type private Term =
    | Cell of string
    | Number of int

type private Content =
    | Literal of int
    | Formula of Term list

let private isCell (text: string) =
    not (isNull text)
    && text.Length = 2
    && text[0] >= 'A' && text[0] <= 'Z'
    && text[1] >= '1' && text[1] <= '9'

let private tryParseNumber allowMinus (text: string) =
    if isNull text || text.Length = 0 then
        None
    else
        let firstDigit = if allowMinus && text[0] = '-' then 1 else 0
        let mutable i = firstDigit
        let mutable digitsOnly = firstDigit < text.Length

        while digitsOnly && i < text.Length do
            if text[i] < '0' || text[i] > '9' then
                digitsOnly <- false
            i <- i + 1

        if digitsOnly then
            match Int32.TryParse text with
            | true, value -> Some value
            | _ -> None
        else
            None

let private tryParseTerm text =
    if isCell text then
        Some (Cell text)
    else
        tryParseNumber false text |> Option.map Number

let private tryParseContent (text: string) =
    if isNull text then
        None
    elif text.Length > 0 && text[0] = '=' then
        if text.Length = 1 then
            None
        else
            let parts = text.Substring(1).Split('+')
            let parsed = parts |> Array.map tryParseTerm
            if parsed |> Array.forall Option.isSome then
                parsed |> Array.map Option.get |> Array.toList |> Formula |> Some
            else
                None
    else
        tryParseNumber true text |> Option.map Literal

let private references content =
    match content with
    | Literal _ -> []
    | Formula terms ->
        terms
        |> List.choose (function Cell cell -> Some cell | Number _ -> None)

let private createsCycle target content sheet =
    let rec visit cell visited =
        if cell = target then
            true, visited
        elif Set.contains cell visited then
            false, visited
        else
            let visited = Set.add cell visited
            match Map.tryFind cell sheet with
            | Some existing ->
                references existing
                |> List.fold (fun (found, seen) reference ->
                    if found then found, seen
                    else visit reference seen
                ) (false, visited)
            | None -> false, visited

    references content
    |> List.fold (fun (found, seen) reference ->
        if found then found, seen
        else visit reference seen
    ) (false, Set.empty)
    |> fst

let private evaluate cell sheet =
    let rec evalCell current memo =
        match Map.tryFind current memo with
        | Some value -> value, memo
        | None ->
            let value, memo =
                match Map.tryFind current sheet with
                | None -> 0, memo
                | Some (Literal value) -> value, memo
                | Some (Formula terms) ->
                    terms
                    |> List.fold (fun (total, cache) term ->
                        match term with
                        | Number value -> total + value, cache
                        | Cell reference ->
                            let referencedValue, cache = evalCell reference cache
                            total + referencedValue, cache
                    ) (0, memo)
            value, Map.add current value memo

    evalCell cell Map.empty |> fst

let private execute sheet (line: string) =
    if isNull line then
        sheet, "INVALID"
    else
        match line.Split(' ') with
        | [| "GET"; cell |] when isCell cell ->
            sheet, evaluate cell sheet |> string
        | [| "SET"; cell; content |] when isCell cell ->
            match tryParseContent content with
            | None -> sheet, "INVALID"
            | Some parsed when createsCycle cell parsed sheet -> sheet, "CYCLE"
            | Some parsed -> Map.add cell parsed sheet, "OK"
        | _ -> sheet, "INVALID"

let run (lines: string list) : string list =
    lines
    |> List.fold (fun (sheet, replies) line ->
        let sheet, reply = execute sheet line
        sheet, reply :: replies
    ) (Map.empty, [])
    |> snd
    |> List.rev
