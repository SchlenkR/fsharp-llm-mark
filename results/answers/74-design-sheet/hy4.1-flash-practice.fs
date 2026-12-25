module Solution

open Given

/// A spreadsheet coordinate: one uppercase letter A-Z and one digit 1-9.
type Cell = private { Index: int }

module Cell =
    let tryParse (text: string) : Cell option =
        if isNull text || text.Length <> 2 then
            None
        elif text[0] >= 'A' && text[0] <= 'Z' && text[1] >= '1' && text[1] <= '9' then
            let column = int text[0] - int 'A'
            let row = int text[1] - int '1'
            Some { Index = column * 9 + row }
        else
            None

type private Term =
    | Literal of int
    | Reference of Cell

type private Content =
    | Constant of int
    | Formula of Term list

/// An immutable collection of cell contents.
type Sheet = private { Entries: Map<Cell, Content> }

let private parseInt (allowMinus: bool) (text: string) : int option =
    if isNull text || text.Length = 0 then
        None
    else
        let negative = allowMinus && text[0] = '-'
        let start = if negative then 1 else 0
        if start = text.Length then
            None
        else
            let limit = if negative then 2147483648L else 2147483647L
            let rec loop position accumulated =
                if position = text.Length then
                    Some(if negative then int (-accumulated) else int accumulated)
                else
                    let ch = text[position]
                    if ch < '0' || ch > '9' then
                        None
                    else
                        let digit = int64 (int ch - int '0')
                        let next = accumulated * 10L + digit
                        if next > limit then
                            None
                        else
                            loop (position + 1) next
            loop start 0L

let private parseTerm (text: string) : Term option =
    match Cell.tryParse text with
    | Some cell -> Some(Reference cell)
    | None -> parseInt false text |> Option.map Literal

let private parseContent (text: string) : Content option =
    if isNull text then
        None
    elif text.Length > 0 && text[0] = '=' then
        let body = text.Substring(1)
        if body.Length = 0 then
            None
        else
            let rec loop terms parts =
                match parts with
                | [] -> Some(Formula(List.rev terms))
                | part :: rest ->
                    match parseTerm part with
                    | Some term -> loop (term :: terms) rest
                    | None -> None
            loop [] (Array.toList (body.Split('+')))
    else
        parseInt true text |> Option.map Constant

let private contentDependencies content =
    match content with
    | Constant _ -> []
    | Formula terms ->
        terms
        |> List.choose (function
            | Reference cell -> Some cell
            | Literal _ -> None)

let private dependenciesOf entries cell =
    match Map.tryFind cell entries with
    | Some content -> contentDependencies content
    | None -> []

let private createsCycle (target: Cell) (content: Content) (sheet: Sheet) =
    let rec push visited pending candidates =
        match candidates with
        | [] -> search visited pending
        | cell :: rest ->
            if cell = target then
                true
            elif Set.contains cell visited then
                push visited pending rest
            else
                push (Set.add cell visited) (cell :: pending) rest
    and search visited pending =
        match pending with
        | [] -> false
        | cell :: rest -> push visited rest (dependenciesOf sheet.Entries cell)
    push Set.empty [] (contentDependencies content)

let rec private evaluateCell (memo: Map<Cell, int>) (entries: Map<Cell, Content>) (cell: Cell) : int * Map<Cell, int> =
    match Map.tryFind cell memo with
    | Some value -> value, memo
    | None ->
        let value, memo =
            match Map.tryFind cell entries with
            | None -> 0L, memo
            | Some content ->
                match content with
                | Constant number -> int64 number, memo
                | Formula terms ->
                    terms
                    |> List.fold (fun (sum, currentMemo) term ->
                        match term with
                        | Literal number -> sum + int64 number, currentMemo
                        | Reference dependency ->
                            let dependencyValue, nextMemo = evaluateCell currentMemo entries dependency
                            sum + int64 dependencyValue, nextMemo) (0L, memo)
        let finalValue = int value
        finalValue, Map.add cell finalValue memo

module Sheet =
    let empty : Sheet = { Entries = Map.empty }

    let edit (cell: Cell) (text: string) (sheet: Sheet) : Result<Sheet, Problem> =
        match parseContent text with
        | None -> Error Unreadable
        | Some content ->
            if createsCycle cell content sheet then
                Error Cycle
            else
                Ok { sheet with Entries = Map.add cell content sheet.Entries }

    let value (cell: Cell) (sheet: Sheet) : int =
        evaluateCell Map.empty sheet.Entries cell |> fst
