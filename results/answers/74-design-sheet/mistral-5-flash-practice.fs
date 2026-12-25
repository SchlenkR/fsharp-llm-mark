module Solution

open Given
open System.Collections.Generic

type Cell = private CellId of int

module Cell =
    let tryParse (text: string) : Cell option =
        if isNull text || text.Length <> 2 then
            None
        else
            let column = text[0]
            let row = text[1]

            if column >= 'A' && column <= 'Z' && row >= '1' && row <= '9' then
                let index = (int column - int 'A') * 9 + (int row - int '1')
                Some (CellId index)
            else
                None

type private Term =
    | Number of int
    | Reference of Cell

type private Entry =
    | Literal of int
    | Formula of Term list

type Sheet = private SheetData of Map<Cell, Entry>

module Sheet =
    let private tryParseNumber allowMinus (text: string) : int option =
        if isNull text || text.Length = 0 then
            None
        else
            let negative = allowMinus && text[0] = '-'
            let firstDigit = if negative then 1 else 0

            if firstDigit = text.Length then
                None
            else
                let limit =
                    if negative then 2147483648L else 2147483647L

                let mutable index = firstDigit
                let mutable value = 0L
                let mutable valid = true

                while valid && index < text.Length do
                    let digitChar = text[index]

                    if digitChar < '0' || digitChar > '9' then
                        valid <- false
                    else
                        let digit = int64 (int digitChar - int '0')

                        if value > (limit - digit) / 10L then
                            valid <- false
                        else
                            value <- value * 10L + digit
                            index <- index + 1

                if not valid || index <> text.Length then
                    None
                elif negative then
                    if value = 2147483648L then
                        Some System.Int32.MinValue
                    else
                        Some (-(int value))
                else
                    Some (int value)

    let private parseTerm (text: string) : Term option =
        match Cell.tryParse text with
        | Some cell -> Some (Reference cell)
        | None -> tryParseNumber false text |> Option.map Number

    let private parseFormula (text: string) : Term list option =
        let parts = text.Split('+')

        let rec parseParts index reversedTerms =
            if index = parts.Length then
                Some (List.rev reversedTerms)
            else
                match parseTerm parts[index] with
                | Some term -> parseParts (index + 1) (term :: reversedTerms)
                | None -> None

        parseParts 0 []

    let private parseEntry (text: string) : Entry option =
        if isNull text then
            None
        elif text.Length > 0 && text[0] = '=' then
            text.Substring(1) |> parseFormula |> Option.map Formula
        else
            tryParseNumber true text |> Option.map Literal

    let private references entry =
        match entry with
        | Literal _ -> []
        | Formula terms ->
            terms
            |> List.choose (function
                | Reference cell -> Some cell
                | Number _ -> None)

    let private createsCycle target contents =
        let rec reachesTarget visited current =
            if current = target then
                true
            elif Set.contains current visited then
                false
            else
                let visited = Set.add current visited

                match Map.tryFind current contents with
                | None -> false
                | Some entry ->
                    references entry
                    |> List.exists (reachesTarget visited)

        match Map.tryFind target contents with
        | None -> false
        | Some entry ->
            references entry
            |> List.exists (reachesTarget Set.empty)

    let empty : Sheet = SheetData Map.empty

    let edit (cell: Cell) (text: string) (sheet: Sheet) : Result<Sheet, Problem> =
        match parseEntry text with
        | None -> Error Unreadable
        | Some entry ->
            let (SheetData contents) = sheet
            let updated = Map.add cell entry contents

            if createsCycle cell updated then
                Error Cycle
            else
                Ok (SheetData updated)

    let value (cell: Cell) (sheet: Sheet) : int =
        let (SheetData contents) = sheet
        let cache = Dictionary<Cell, int>()

        let rec valueOfCell current =
            match cache.TryGetValue(current) with
            | true, cached -> cached
            | false, _ ->
                let result =
                    match Map.tryFind current contents with
                    | None -> 0
                    | Some (Literal number) -> number
                    | Some (Formula terms) ->
                        terms
                        |> List.fold (fun total term ->
                            let termValue =
                                match term with
                                | Number number -> int64 number
                                | Reference reference -> int64 (valueOfCell reference)

                            total + termValue) 0L
                        |> int

                cache.Add(current, result)
                result

        valueOfCell cell
