module Solution

open System

type Cell = Cell of string

type Term =
    | Number of int
    | Reference of Cell

type Content =
    | Value of int
    | Formula of Term list

type Command =
    | Set of Cell * Content
    | Get of Cell

type Reply =
    | Stored
    | Shown of int
    | Cycle
    | Invalid

let parseCell (text: string) =
    if text.Length = 2 && text[0] >= 'A' && text[0] <= 'Z' && text[1] >= '1' && text[1] <= '9'
    then Some (Cell text)
    else None

let parseDigits (text: string) =
    if text <> "" && Seq.forall Char.IsAsciiDigit text then Some (int text) else None

let parseTerm text =
    match parseCell text with
    | Some cell -> Some (Reference cell)
    | None -> parseDigits text |> Option.map Number

let parseContent (text: string) =
    if text.StartsWith '=' then
        let terms = text.Substring(1).Split '+' |> Array.toList |> List.map parseTerm
        if List.forall Option.isSome terms then Some (Formula (List.choose id terms)) else None
    elif text.StartsWith '-' then
        parseDigits (text.Substring 1) |> Option.map (fun n -> Value -n)
    else
        parseDigits text |> Option.map Value

let parse (line: string) =
    match line.Split ' ' with
    | [| "SET"; cell; content |] ->
        match parseCell cell, parseContent content with
        | Some cell, Some content -> Some (Set (cell, content))
        | _ -> None
    | [| "GET"; cell |] -> parseCell cell |> Option.map Get
    | _ -> None

let references content =
    match content with
    | Value _ -> []
    | Formula terms -> terms |> List.choose (function Reference cell -> Some cell | Number _ -> None)

let rec dependsOn target sheet cell =
    cell = target
    || (Map.tryFind cell sheet
        |> Option.map references
        |> Option.defaultValue []
        |> List.exists (dependsOn target sheet))

let rec valueOf sheet cell =
    match Map.tryFind cell sheet with
    | None -> 0
    | Some (Value n) -> n
    | Some (Formula terms) ->
        terms
        |> List.sumBy (function
            | Number n -> n
            | Reference other -> valueOf sheet other)

let step sheet command =
    match command with
    | None -> Invalid, sheet
    | Some (Get cell) -> Shown (valueOf sheet cell), sheet
    | Some (Set (cell, content)) ->
        if references content |> List.exists (dependsOn cell sheet)
        then Cycle, sheet
        else Stored, Map.add cell content sheet

let render reply =
    match reply with
    | Stored -> "OK"
    | Shown value -> string value
    | Cycle -> "CYCLE"
    | Invalid -> "INVALID"

let run lines =
    lines
    |> List.mapFold (fun sheet line -> step sheet (parse line)) Map.empty
    |> fst
    |> List.map render
