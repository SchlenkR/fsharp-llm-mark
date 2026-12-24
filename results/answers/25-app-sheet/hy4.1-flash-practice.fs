module Solution

open System
open System.Collections.Generic

type private Term =
    | Literal of int
    | CellRef of int

type private Content =
    | Number of int
    | Formula of Term list

let private cellIndex (text: string) : int option =
    if text.Length <> 2 then
        None
    else
        let column = text[0]
        let row = text[1]
        if column >= 'A' && column <= 'Z' && row >= '1' && row <= '9' then
            Some ((int column - int 'A') * 9 + (int row - int '1'))
        else
            None

let private toInt32Wrapping (value: int64) : int =
    let lowBits = value &&& 0xFFFFFFFFL
    if lowBits >= 2147483648L then
        int (lowBits - 4294967296L)
    else
        int lowBits

let private parseUnsignedNumber (limit: int64) (text: string) : int64 option =
    if text.Length = 0 then
        None
    else
        let mutable value = 0L
        let mutable valid = true

        for ch in text do
            if valid then
                if ch < '0' || ch > '9' then
                    valid <- false
                else
                    let digit = int64 (int ch - int '0')
                    if value > (limit - digit) / 10L then
                        valid <- false
                    else
                        value <- value * 10L + digit

        if valid then Some value else None

let private parseNumber (text: string) : int option =
    if text.Length = 0 then
        None
    elif text[0] = '-' then
        parseUnsignedNumber 2147483648L (text.Substring(1))
        |> Option.map (fun magnitude -> toInt32Wrapping (-magnitude))
    else
        parseUnsignedNumber 2147483647L text
        |> Option.map toInt32Wrapping

let private parseTerm (text: string) : Term option =
    match cellIndex text with
    | Some cell -> Some (CellRef cell)
    | None ->
        parseUnsignedNumber 2147483647L text
        |> Option.map (fun value -> Literal (toInt32Wrapping value))

let private parseContent (text: string) : Content option =
    if text.Length = 0 then
        None
    elif text[0] = '=' then
        let body = text.Substring(1)
        if body.Length = 0 then
            None
        else
            let parts = body.Split([| '+' |])
            if parts |> Array.exists (fun part -> part.Length = 0) then
                None
            else
                let rec parseParts index acc =
                    if index = parts.Length then
                        Some (Formula (List.rev acc))
                    else
                        match parseTerm parts[index] with
                        | Some term -> parseParts (index + 1) (term :: acc)
                        | None -> None

                parseParts 0 []
    else
        parseNumber text |> Option.map Number

let private dependencies (content: Content) : Set<int> =
    match content with
    | Number _ -> Set.empty
    | Formula terms ->
        terms
        |> List.choose (function
            | CellRef cell -> Some cell
            | Literal _ -> None)
        |> Set.ofList

let private createsCycle (sheet: Map<int, Content>) (target: int) (content: Content) : bool =
    let rec search (pending: int list) (visited: Set<int>) =
        match pending with
        | [] -> false
        | cell :: rest ->
            if cell = target then
                true
            elif Set.contains cell visited then
                search rest visited
            else
                let visited' = Set.add cell visited
                let next =
                    match Map.tryFind cell sheet with
                    | Some current -> dependencies current
                    | None -> Set.empty

                search (Set.toList next @ rest) visited'

    search (Set.toList (dependencies content)) Set.empty

let private evaluate (sheet: Map<int, Content>) (cell: int) : int =
    let memo = Dictionary<int, int>()

    let rec eval current =
        match memo.TryGetValue current with
        | true, value -> value
        | false, _ ->
            let content =
                match Map.tryFind current sheet with
                | Some found -> found
                | None -> Number 0

            let value =
                match content with
                | Number number -> number
                | Formula terms ->
                    let mutable lowBits = 0L

                    for term in terms do
                        let addend =
                            match term with
                            | Literal number -> int64 number
                            | CellRef reference -> int64 (eval reference)

                        lowBits <- (lowBits + (addend &&& 0xFFFFFFFFL)) &&& 0xFFFFFFFFL

                    toInt32Wrapping lowBits

            memo[current] <- value
            value

    eval cell

let private executeNonNull (sheet: Map<int, Content>) (line: string) : string * Map<int, Content> =
    let tokens = line.Split([| ' ' |])

    match tokens with
    | [| "SET"; cellText; contentText |] ->
        match cellIndex cellText, parseContent contentText with
        | Some cell, Some content ->
            if createsCycle sheet cell content then
                "CYCLE", sheet
            else
                "OK", Map.add cell content sheet
        | _ -> "INVALID", sheet
    | [| "GET"; cellText |] ->
        match cellIndex cellText with
        | Some cell -> string (evaluate sheet cell), sheet
        | None -> "INVALID", sheet
    | _ -> "INVALID", sheet

let private execute (sheet: Map<int, Content>) (line: string) : string * Map<int, Content> =
    if isNull line then
        "INVALID", sheet
    else
        executeNonNull sheet line

let run (lines: string list) : string list =
    let _, replies =
        List.fold
            (fun (sheet, acc) line ->
                let reply, sheet' = execute sheet line
                sheet', reply :: acc)
            (Map.empty<int, Content>, [])
            lines

    List.rev replies
