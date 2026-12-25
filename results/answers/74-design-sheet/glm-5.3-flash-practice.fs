module Solution

open Given

/// A cell of the spreadsheet, for example B7. The only way to get one is
/// Cell.tryParse.
[<Struct>]
type Cell =
    private CellRep of int

[<RequireQualifiedAccess>]
[<CompilationRepresentation(CompilationRepresentationFlags.ModuleSuffix)>]
module Cell =
    /// One letter A to Z followed by one digit 1 to 9, for example B7.
    /// Everything else gives None.
    let tryParse (text: string) : Cell option =
        let isName (s: string) =
            s.Length = 2
            && s.[0] >= 'A' && s.[0] <= 'Z'
            && s.[1] >= '1' && s.[1] <= '9'
        if not (isNull text) && isName text then
            Some (CellRep((int text.[0] - int 'A') * 9 + (int text.[1] - int '1')))
        else
            None

/// The cells A1 to Z9 are encoded as one index 0 to 233.
let private cellIndex (CellRep index) = index

let private cellCount = 26 * 9

let private isDigit (c: char) = '0' <= c && c <= '9'

/// The value of a validated string of digits, negated when neg is true.
/// None when the value does not fit into an int.
let private digitsValue (neg: bool) (digits: string) : int option =
    let digits = digits.TrimStart [| '0' |]
    if digits.Length = 0 then
        Some 0
    elif digits.Length > 10 then
        None
    else
        let mutable acc = 0L
        for c in digits do
            acc <- acc * 10L + int64 (int c - int '0')
        let value = if neg then -acc else acc
        if value >= int64 System.Int32.MinValue && value <= int64 System.Int32.MaxValue then
            Some (int value)
        else
            None

/// A number: an optional minus sign followed by digits, for example -12.
let private tryParseNumber (text: string) : int option =
    match text with
    | null -> None
    | _ when text.Length = 0 -> None
    | _ when text.[0] = '-' ->
        let digits = text.Substring 1
        if digits.Length > 0 && Seq.forall isDigit digits then digitsValue true digits
        else None
    | _ when Seq.forall isDigit text -> digitsValue false text
    | _ -> None

/// One addend of a formula: a cell or a number without a sign.
type private Term =
    | Ref of Cell
    | Const of int

/// What somebody typed into a cell, parsed once when it was typed.
type private Content =
    | Number of int
    | Formula of Term list

let private tryTerm (text: string) : Term option =
    match Cell.tryParse text with
    | Some cell -> Some (Ref cell)
    | None ->
        if text.Length > 0 && Seq.forall isDigit text then
            digitsValue false text |> Option.map Const
        else
            None

/// A formula: = followed by one or more terms joined by +, for example
/// =A1+B2+10.
let private tryParseFormula (text: string) : Content option =
    if isNull text || text.Length = 0 || text.[0] <> '=' then
        None
    else
        let parts = text.Substring(1).Split '+'
        let rec loop acc index =
            if index = parts.Length then Some (List.rev acc)
            else
                match tryTerm parts.[index] with
                | Some term -> loop (term :: acc) (index + 1)
                | None -> None
        loop [] 0 |> Option.map Formula

/// The cells that formula terms refer to.
let private refsOfTerms (terms: Term list) : Cell list =
    terms
    |> List.choose (function
        | Ref cell -> Some cell
        | Const _ -> None)

/// A spreadsheet: the parsed content of all cells that have been edited.
/// Sheets are immutable, editing gives a new sheet.
type Sheet =
    private SheetRep of Map<Cell, Content>

[<RequireQualifiedAccess>]
[<CompilationRepresentation(CompilationRepresentationFlags.ModuleSuffix)>]
module Sheet =
    /// A sheet without any content.
    let empty : Sheet = SheetRep Map.empty

    let private refsOf (content: Content) : Cell list =
        match content with
        | Number _ -> []
        | Formula terms -> refsOfTerms terms

    /// The cells that the current content of a cell refers to.
    let private refsIn (map: Map<Cell, Content>) (cell: Cell) : Cell list =
        match Map.tryFind cell map with
        | Some (Formula terms) -> refsOfTerms terms
        | _ -> []

    /// True when following the references of the new content through the
    /// current sheet leads back to the edited cell.
    let private createsCycle (target: Cell) (map: Map<Cell, Content>) (content: Content) : bool =
        let visited = Array.create cellCount false
        let rec go frontier =
            match frontier with
            | [] -> false
            | cell :: rest ->
                if cell = target then true
                elif visited.[cellIndex cell] then go rest
                else
                    visited.[cellIndex cell] <- true
                    go (refsIn map cell @ rest)
        go (refsOf content)

    /// Parses the text and stores it in the cell of the given sheet. The sheet
    /// passed in stays as it was. Unreadable when the text is neither a number
    /// nor a formula or when a number does not fit into an int, Cycle when the
    /// cell would depend on itself.
    let edit (cell: Cell) (text: string) (sheet: Sheet) : Result<Sheet, Problem> =
        let (SheetRep map) = sheet
        match tryParseNumber text with
        | Some number -> Ok (SheetRep (Map.add cell (Number number) map))
        | None ->
            match tryParseFormula text with
            | Some content when not (createsCycle cell map content) ->
                Ok (SheetRep (Map.add cell content map))
            | Some _ -> Error Cycle
            | None -> Error Unreadable

    /// The current value of the cell, 0 for a cell without content. Formulas
    /// follow the current values of the cells they refer to.
    let value (cell: Cell) (sheet: Sheet) : int =
        let (SheetRep map) = sheet
        let cache : int option array = Array.create cellCount None
        let rec eval c =
            match cache.[cellIndex c] with
            | Some v -> v
            | None ->
                let v =
                    match Map.tryFind c map with
                    | None -> 0
                    | Some (Number n) -> n
                    | Some (Formula terms) ->
                        (0, terms)
                        ||> List.fold (fun acc term ->
                            match term with
                            | Const n -> acc + n
                            | Ref r -> acc + eval r)
                cache.[cellIndex c] <- Some v
                v
        eval cell
