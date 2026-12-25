module Solution

open Given

/// A spreadsheet cell reference.  The representation is deliberately private so
/// that references can only be obtained through Cell.tryParse.
type Cell = private Cell of int

module Cell =
    /// Parse a reference consisting of A-Z followed by 1-9.
    let tryParse (text: string) : Cell option =
        if System.String.IsNullOrEmpty text || text.Length <> 2 then
            None
        else
            let letter = text.[0]
            let digit = text.[1]
            if letter >= 'A' && letter <= 'Z' && digit >= '1' && digit <= '9' then
                let code = (int letter - int 'A') * 9 + (int digit - int '1')
                Some (Cell code)
            else
                None

type private SheetTerm =
    | TermCell of Cell
    | TermNumber of int

type private SheetEntry =
    | EntryNumber of int
    | EntryFormula of SheetTerm list

/// An immutable collection of parsed cell contents.
type Sheet = private Sheet of Map<Cell, SheetEntry>

module Sheet =
    /// Parse ASCII digits without allowing Int32.Parse's extra syntax or
    /// overflowing while inspecting a long input.  negative also permits the
    /// magnitude 2147483648, which is needed for Int32.MinValue.
    let private tryParseDigits (negative: bool) (digits: string) : int option =
        if System.String.IsNullOrEmpty digits then
            None
        else
            let limit = if negative then 2147483648L else 2147483647L
            let mutable value = 0L
            let mutable valid = true
            let mutable index = 0
            while index < digits.Length && valid do
                let c = digits.[index]
                if c < '0' || c > '9' then
                    valid <- false
                else
                    let digit = int64 (int c - int '0')
                    if value > (limit - digit) / 10L then
                        valid <- false
                    else
                        value <- value * 10L + digit
                index <- index + 1
            if not valid then
                None
            elif negative then
                if value = 2147483648L then Some System.Int32.MinValue
                else Some (int (-value))
            else
                Some (int value)

    let private tryParseUnsigned (text: string) : int option =
        tryParseDigits false text

    let private tryParseSigned (text: string) : int option =
        if System.String.IsNullOrEmpty text then
            None
        else
            let negative = text.[0] = '-'
            let digits = if negative then text.Substring(1) else text
            tryParseDigits negative digits

    let private tryParseTerm (text: string) : SheetTerm option =
        match Cell.tryParse text with
        | Some cell -> Some (TermCell cell)
        | None ->
            match tryParseUnsigned text with
            | Some number -> Some (TermNumber number)
            | None -> None

    let rec private parseTerms (terms: SheetTerm list) (parts: string list) : SheetTerm list option =
        match parts with
        | [] ->
            if List.isEmpty terms then None
            else Some (List.rev terms)
        | part :: rest ->
            match tryParseTerm part with
            | Some term -> parseTerms (term :: terms) rest
            | None -> None

    let private parseFormula (text: string) : SheetEntry option =
        let body = text.Substring(1)
        if body.Length = 0
           || body.[0] = '+'
           || body.[body.Length - 1] = '+'
           || body.Contains("++") then
            None
        else
            let parts = body.Split([| '+' |], System.StringSplitOptions.None) |> Array.toList
            match parseTerms [] parts with
            | Some terms -> Some (EntryFormula terms)
            | None -> None

    let private parseEntry (text: string) : SheetEntry option =
        if System.String.IsNullOrEmpty text then
            None
        elif text.[0] = '=' then
            parseFormula text
        else
            match tryParseSigned text with
            | Some number -> Some (EntryNumber number)
            | None -> None

    let private references (entry: SheetEntry) : Cell list =
        match entry with
        | EntryNumber _ -> []
        | EntryFormula terms ->
            terms
            |> List.choose (function
                | TermCell cell -> Some cell
                | TermNumber _ -> None)

    /// Check whether following references from refs can reach target.  The
    /// supplied map is the prospective sheet, so old outgoing references of the
    /// edited cell are not accidentally retained.
    let private createsCycle (target: Cell) (entries: Map<Cell, SheetEntry>) (refs: Cell list) =
        let rec search pending visited =
            match pending with
            | [] -> false
            | current :: rest ->
                if current = target then
                    true
                elif Set.contains current visited then
                    search rest visited
                else
                    let visited = Set.add current visited
                    let next =
                        match Map.tryFind current entries with
                        | Some entry -> references entry
                        | None -> []
                    search (next @ rest) visited
        search refs Set.empty

    /// The empty sheet.
    let empty : Sheet = Sheet Map.empty

    /// Parse and install a cell's content, returning an error without changing
    /// the input sheet if the text is unreadable or would introduce a cycle.
    let edit (cell: Cell) (text: string) (sheet: Sheet) : Result<Sheet, Problem> =
        match parseEntry text with
        | None -> Error Unreadable
        | Some entry ->
            let (Sheet entries) = sheet
            let updated = Map.add cell entry entries
            let refs = references entry
            if createsCycle cell updated refs then
                Error Cycle
            else
                Ok (Sheet updated)

    /// Evaluate a cell using the contents in this immutable sheet.  Missing
    /// cells are zero; memoization makes shared references inexpensive.
    let value (cell: Cell) (sheet: Sheet) : int =
        let (Sheet entries) = sheet
        let rec evaluate current visiting memo =
            if Set.contains current visiting then
                Error Cycle
            else
                match Map.tryFind current memo with
                | Some number -> Ok (number, memo)
                | None ->
                    let visiting = Set.add current visiting
                    match Map.tryFind current entries with
                    | None -> Ok (0, Map.add current 0 memo)
                    | Some (EntryNumber number) -> Ok (number, Map.add current number memo)
                    | Some (EntryFormula terms) ->
                        let rec evaluateTerms remaining (total: int64) memo =
                            match remaining with
                            | [] -> Ok (int total, memo)
                            | term :: rest ->
                                match term with
                                | TermNumber number ->
                                    evaluateTerms rest (total + int64 number) memo
                                | TermCell referenced ->
                                    match evaluate referenced visiting memo with
                                    | Error problem -> Error problem
                                    | Ok (number, memo) ->
                                        evaluateTerms rest (total + int64 number) memo
                        match evaluateTerms terms 0L memo with
                        | Error problem -> Error problem
                        | Ok (number, memo) -> Ok (number, Map.add current number memo)
        match evaluate cell Set.empty Map.empty with
        | Ok (number, _) -> number
        | Error _ -> 0
