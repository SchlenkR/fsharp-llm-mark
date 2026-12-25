module Solution

open Given

type Cell = CellText of string

type Term =
    | Reference of Cell
    | NumberTerm of int

type Content =
    | Literal of int
    | Expression of Term list

type Sheet =
    | Contents of Map<string, Content>

module Cell =
    let tryParse (text: string) : Cell option =
        if text.Length = 2
           && text.[0] >= 'A' && text.[0] <= 'Z'
           && text.[1] >= '1' && text.[1] <= '9' then
            Some (CellText text)
        else
            None

module Sheet =
    let private digitsCap = 2147483648L

    let private tryParseDigits (cap: int64) (text: string) : int64 option =
        if text.Length = 0 then
            None
        else
            let mutable acc = 0L
            let mutable ok = true
            for i = 0 to text.Length - 1 do
                let c = text.[i]
                if c >= '0' && c <= '9' then
                    let d = (int64 c) - (int64 '0')
                    if acc > (cap - d) / 10L then
                        ok <- false
                    else
                        acc <- acc * 10L + d
                else
                    ok <- false
            if ok then Some acc else None

    let private tryParseNumber (text: string) : int option =
        if text.Length = 0 then
            None
        elif text.[0] = '-' then
            match tryParseDigits digitsCap (text.Substring(1)) with
            | Some v when v = digitsCap -> Some System.Int32.MinValue
            | Some v -> Some (- int v)
            | None -> None
        else
            tryParseDigits (int64 System.Int32.MaxValue) text
            |> Option.map int

    let private tryParseExpression (body: string) : Content option =
        if body.Length = 0 then
            None
        else
            let terms = ResizeArray<Term>()
            let mutable ok = true
            for part in body.Split('+') do
                if not ok then
                    ()
                elif part.Length = 0 then
                    ok <- false
                else
                    match Cell.tryParse part with
                    | Some cell -> terms.Add(Reference cell)
                    | None ->
                        match tryParseDigits (int64 System.Int32.MaxValue) part with
                        | Some v -> terms.Add(NumberTerm (int v))
                        | None -> ok <- false
            if ok && terms.Count > 0 then
                Some (Expression (terms |> Seq.toList))
            else
                None

    let private parseContent (text: string) : Content option =
        if text.Length > 0 && text.[0] = '=' then
            tryParseExpression (text.Substring(1))
        else
            tryParseNumber text |> Option.map Literal

    let private key (cell: Cell) =
        let (CellText text) = cell
        text

    let private referenced (content: Content) : Cell list =
        match content with
        | Literal _ -> []
        | Expression terms ->
            terms
            |> List.choose (function Reference cell -> Some cell | NumberTerm _ -> None)

    let private createsCycle (edited: string) (content: Content) (contents: Map<string, Content>) : bool =
        let mutable found = false
        let rec expand (seen: Set<string>) (pending: Cell list) =
            if found then
                ()
            else
                match pending with
                | [] -> ()
                | cell :: rest ->
                    let cellKey = key cell
                    if cellKey = edited then
                        found <- true
                    elif Set.contains cellKey seen then
                        expand seen rest
                    else
                        let refs =
                            match Map.tryFind cellKey contents with
                            | Some c -> referenced c
                            | None -> []
                        expand (Set.add cellKey seen) (refs @ rest)
        expand Set.empty (referenced content)
        found

    let private evaluate (contents: Map<string, Content>) (cell: Cell) : int =
        let rec go (seen: Set<string>) (current: Cell) : int =
            let currentKey = key current
            match Map.tryFind currentKey contents with
            | None -> 0
            | Some content ->
                match content with
                | Literal value -> value
                | Expression terms ->
                    if Set.contains currentKey seen then
                        0
                    else
                        let seen' = Set.add currentKey seen
                        terms
                        |> List.sumBy (function
                            | Reference referencedCell -> go seen' referencedCell
                            | NumberTerm value -> value)
        go Set.empty cell

    let empty : Sheet = Contents Map.empty

    let edit (cell: Cell) (text: string) (sheet: Sheet) : Result<Sheet, Problem> =
        match parseContent text with
        | None -> Error Unreadable
        | Some content ->
            let (Contents contents) = sheet
            let cellKey = key cell
            let updated = Map.add cellKey content contents
            if createsCycle cellKey content updated then
                Error Cycle
            else
                Ok (Contents updated)

    let value (cell: Cell) (sheet: Sheet) : int =
        let (Contents contents) = sheet
        evaluate contents cell
