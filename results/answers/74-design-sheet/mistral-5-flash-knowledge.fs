module Solution

open System
open System.Collections.Generic
open Given

type Cell = private | CellId of string

module Cell =
    let tryParse (text: string) : Cell option =
        if isNull text || text.Length <> 2 then
            None
        else
            let letter = text.[0]
            let digit = text.[1]
            if letter >= 'A' && letter <= 'Z' && digit >= '1' && digit <= '9' then
                Some (CellId text)
            else
                None

type private Term =
    | Constant of int
    | Reference of Cell

type private Content =
    | Number of int
    | Formula of Term list

type Sheet = private | SheetData of Map<Cell, Content>

module Sheet =
    let empty : Sheet = SheetData Map.empty

    let private tryParseNumber (allowMinus: bool) (text: string) : int option =
        if isNull text || text.Length = 0 then
            None
        else
            let negative = allowMinus && text.[0] = '-'
            let firstDigit = if negative then 1 else 0

            if firstDigit = text.Length then
                None
            else
                let limit = if negative then 2147483648UL else 2147483647UL
                let limitDiv10 = limit / 10UL
                let limitMod10 = limit % 10UL
                let mutable index = firstDigit
                let mutable magnitude = 0UL
                let mutable valid = true

                while valid && index < text.Length do
                    let c = text.[index]
                    if c < '0' || c > '9' then
                        valid <- false
                    else
                        let digit = uint64 (int c - int '0')
                        if magnitude > limitDiv10 || (magnitude = limitDiv10 && digit > limitMod10) then
                            valid <- false
                        else
                            magnitude <- magnitude * 10UL + digit
                    index <- index + 1

                if not valid then
                    None
                elif negative then
                    if magnitude = 2147483648UL then
                        Some Int32.MinValue
                    else
                        Some (-(int magnitude))
                else
                    Some (int magnitude)

    let private tryParseTerm (text: string) : Term option =
        match Cell.tryParse text with
        | Some cell -> Some (Reference cell)
        | None -> Option.map Constant (tryParseNumber false text)

    let private tryParseContent (text: string) : Content option =
        if isNull text then
            None
        elif text.Length > 0 && text.[0] = '=' then
            let body = text.Substring(1)
            if body.Length = 0 then
                None
            else
                let parts = body.Split([| '+' |])
                let rec parseParts (index: int) (acc: Term list) : Content option =
                    if index = parts.Length then
                        Some (Formula (List.rev acc))
                    else
                        match tryParseTerm parts.[index] with
                        | Some term -> parseParts (index + 1) (term :: acc)
                        | None -> None
                parseParts 0 []
        else
            Option.map Number (tryParseNumber true text)

    let private createsCycle (target: Cell) (content: Content) (sheet: Sheet) : bool =
        let (SheetData cells) = sheet

        let rec reachesTarget (visited: Set<Cell>) (current: Cell) : bool =
            if current = target then
                true
            elif Set.contains current visited then
                false
            else
                match Map.tryFind current cells with
                | Some (Formula terms) ->
                    let visited' = Set.add current visited
                    terms
                    |> List.exists (function
                        | Reference next -> reachesTarget visited' next
                        | Constant _ -> false)
                | Some (Number _) -> false
                | None -> false

        match content with
        | Number _ -> false
        | Formula terms ->
            terms
            |> List.exists (function
                | Reference next -> reachesTarget Set.empty next
                | Constant _ -> false)

    let edit (cell: Cell) (text: string) (sheet: Sheet) : Result<Sheet, Problem> =
        match tryParseContent text with
        | None -> Error Unreadable
        | Some content ->
            if createsCycle cell content sheet then
                Error Cycle
            else
                let (SheetData cells) = sheet
                Ok (SheetData (Map.add cell content cells))

    let value (cell: Cell) (sheet: Sheet) : int =
        let (SheetData cells) = sheet
        let cache = Dictionary<Cell, int>()

        let rec evaluate (current: Cell) : int =
            match cache.TryGetValue(current) with
            | true, cached -> cached
            | false, _ ->
                let result =
                    match Map.tryFind current cells with
                    | None -> 0
                    | Some (Number number) -> number
                    | Some (Formula terms) ->
                        let mutable total = 0L
                        for term in terms do
                            match term with
                            | Constant number ->
                                total <- total + int64 number
                            | Reference reference ->
                                total <- total + int64 (evaluate reference)
                        int total
                cache.Add(current, result)
                result

        evaluate cell
