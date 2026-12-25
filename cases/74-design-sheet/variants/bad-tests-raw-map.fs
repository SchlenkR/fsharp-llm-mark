module Solution

open System
open System.Globalization
open Given

type Cell = private Cell of column: char * row: char

type Term =
    | Number of int
    | Reference of Cell

type Content =
    | Constant of int
    | Formula of Term list

type Sheet = internal Sheet of Map<Cell, Content>

let private tryParseNumber (text: string) =
    match Int32.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture) with
    | true, number when not (text.StartsWith '+') -> Some number
    | _ -> None

module Cell =
    let tryParse (text: string) =
        match List.ofSeq text with
        | [column; row] when Char.IsAsciiLetterUpper column && Char.IsBetween(row, '1', '9') -> Some (Cell (column, row))
        | _ -> None

module private Content =
    let private tryParseTerm text =
        match Cell.tryParse text with
        | Some cell -> Some (Reference cell)
        | None when text.StartsWith '-' -> None
        | None -> tryParseNumber text |> Option.map Number

    let tryParse (text: string) =
        if text.StartsWith '=' then
            let terms = text.Substring(1).Split '+' |> List.ofArray |> List.map tryParseTerm
            if List.forall Option.isSome terms then Some (Formula (List.choose id terms)) else None
        else
            tryParseNumber text |> Option.map Constant

    let references content =
        match content with
        | Constant _ -> []
        | Formula terms -> terms |> List.choose (function Reference cell -> Some cell | Number _ -> None)

module Sheet =
    let empty = Sheet Map.empty
    let ofText (_: string) = empty

    let rec private dependsOn target contents cell =
        cell = target
        || (Map.tryFind cell contents
            |> Option.map Content.references
            |> Option.defaultValue []
            |> List.exists (dependsOn target contents))

    let edit cell text (Sheet contents) =
        match Content.tryParse text with
        | None -> Error Unreadable
        | Some content when Content.references content |> List.exists (dependsOn cell contents) -> Error Cycle
        | Some content -> Ok (Sheet (Map.add cell content contents))

    let rec value cell (Sheet contents as sheet) =
        match Map.tryFind cell contents with
        | None -> 0
        | Some (Constant number) -> number
        | Some (Formula terms) ->
            terms
            |> List.sumBy (function
                | Number number -> number
                | Reference other -> value other sheet)
