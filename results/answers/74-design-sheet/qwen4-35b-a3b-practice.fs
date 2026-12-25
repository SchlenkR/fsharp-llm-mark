module Solution

open Given

/// One place on a spreadsheet: one letter from A to Z, then one digit from 1 to 9.
type Cell = private { Column: char; Row: char }

/// What a cell holds. A formula keeps the cells it adds up together with the numbers it adds up.
type private Entry =
    | Number of int
    | Formula of Cell list * int

/// A spreadsheet: what every cell that has content holds.
type Sheet = private { Contents: Map<Cell, Entry> }

/// Reads the addresses of cells.
module Cell =

    /// <summary>Reads a cell address.</summary>
    /// <param name="text">Must be one letter from A to Z followed by one digit from 1 to 9, and nothing else.</param>
    /// <returns>The named cell, or None when the text is not such an address.</returns>
    let tryParse (text: string) : Cell option =
        if text.Length = 2 then
            let column = text.[0]
            let row = text.[1]

            if column >= 'A' && column <= 'Z' && row >= '1' && row <= '9' then
                Some { Column = column; Row = row }
            else
                None
        else
            None

/// Reads typed text and changes sheets.
module Sheet =

    let private largestMagnitude = 4000000000L

    /// <summary>Reads a run of digits, stopping as soon as it grows past what an int holds.</summary>
    let private readDigits (text: string) : int64 option =
        if text.Length = 0 then
            None
        else
            let rec go (rest: string) (total: int64) : int64 option =
                if rest.Length = 0 then
                    Some total
                else
                    let digit = rest.[0]

                    if digit < '0' || digit > '9' then
                        None
                    else
                        let next = total * 10L + int64 (int digit - 48)

                        if next > largestMagnitude then
                            None
                        else
                            go (rest.Substring(1)) next

            go text 0L

    /// <summary>Reads a number: an optional minus sign followed by digits that fit into an int.</summary>
    let private readNumber (text: string) : int option =
        let negative = text.Length > 0 && text.[0] = '-'
        let digits = if negative then text.Substring(1) else text

        match readDigits digits with
        | None -> None
        | Some magnitude ->
            let value = if negative then -magnitude else magnitude

            if value >= int64 System.Int32.MinValue && value <= int64 System.Int32.MaxValue then
                Some (int value)
            else
                None

    /// <summary>Reads one term of a formula: a cell, or a number without a sign.</summary>
    let private readTerm (text: string) : (Cell list * int) option =
        match Cell.tryParse text with
        | Some cell -> Some ([ cell ], 0)
        | None ->
            readDigits text
            |> Option.bind (fun magnitude ->
                if magnitude > int64 System.Int32.MaxValue then
                    None
                else
                    Some (int magnitude))
            |> Option.map (fun value -> ([], value))

    /// <summary>Reads a formula: '=' followed by one or more terms joined by '+'.</summary>
    let private readFormula (text: string) : Entry option =
        let rec readTerms (rest: string list) (cells: Cell list) (numbers: int) : (Cell list * int) option =
            match rest with
            | [] -> Some (cells, numbers)
            | segment :: tail ->
                match readTerm segment with
                | None -> None
                | Some (segmentCells, segmentNumber) -> readTerms tail (cells @ segmentCells) (numbers + segmentNumber)

        if text.Length = 0 then
            None
        else
            readTerms (text.Split [| '+' |] |> Array.toList) [] 0
            |> Option.map (fun (cells, numbers) -> Formula (cells, numbers))

    /// <summary>Reads typed text once, as a number or as a formula.</summary>
    let private readText (text: string) : Entry option =
        if text.Length > 0 && text.[0] = '=' then
            readFormula (text.Substring(1))
        else
            readNumber text |> Option.map Number

    /// <summary>The cells a formula adds up.</summary>
    let private readReferences (entry: Entry) : Cell list =
        match entry with
        | Number _ -> []
        | Formula (cells, _) -> cells

    /// <summary>The value in a cell, following what the cells it refers to hold now.</summary>
    let private readValue (cell: Cell) (contents: Map<Cell, Entry>) : int =
        let read = System.Collections.Generic.Dictionary<Cell, int>()

        let rec go (target: Cell) : int =
            match read.TryGetValue target with
            | true, stored -> stored
            | _ ->
                let value =
                    match Map.tryFind target contents with
                    | None -> 0
                    | Some (Number value) -> value
                    | Some (Formula (cells, numbers)) ->
                        cells
                        |> List.fold (fun total referenced -> total + go referenced) numbers

                read.[target] <- value
                value

        go cell

    /// <summary>True when one of the starting cells reaches the target cell through the sheet.</summary>
    let private reaches (target: Cell) (starts: Cell list) (contents: Map<Cell, Entry>) : bool =
        let rec explore (seen: Set<Cell>) (todo: Cell list) : bool =
            match todo with
            | [] -> false
            | cell :: rest ->
                if cell = target then
                    true
                elif Set.contains cell seen then
                    explore seen rest
                else
                    let next =
                        match Map.tryFind cell contents with
                        | Some (Formula (cells, _)) -> cells @ rest
                        | _ -> rest

                    explore (Set.add cell seen) next

        explore Set.empty starts

    /// <summary>The sheet with no content.</summary>
    let empty : Sheet = { Contents = Map.empty }

    /// <summary>Puts typed text into a cell.</summary>
    /// <param name="cell">The cell to change.</param>
    /// <param name="text">A number or a formula, without spaces.</param>
    /// <param name="sheet">The sheet to change; it stays as it was.</param>
    /// <returns>The new sheet, or Unreadable when the text is neither a number nor a formula, or Cycle when the cell would depend on itself.</returns>
    let edit (cell: Cell) (text: string) (sheet: Sheet) : Result<Sheet, Problem> =
        match readText text with
        | None -> Error Unreadable
        | Some entry ->
            if reaches cell (readReferences entry) sheet.Contents then
                Error Cycle
            else
                Ok { Contents = sheet.Contents |> Map.add cell entry }

    /// <summary>The value in a cell now.</summary>
    /// <param name="cell">The cell to read.</param>
    /// <param name="sheet">The sheet to read.</param>
    /// <returns>The value, which is 0 when the cell has no content.</returns>
    let value (cell: Cell) (sheet: Sheet) : int = readValue cell sheet.Contents
