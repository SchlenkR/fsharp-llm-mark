module Solution

type Cell = private CellData of char * int

module Cell =
    let tryParse (text: string) : Cell option =
        if isNull text then
            None
        elif text.Length = 2 then
            let letter = text.[0]
            let digit = text.[1]
            if letter >= 'A' && letter <= 'Z' && digit >= '1' && digit <= '9' then
                Some (CellData (letter, int digit - int '0'))
            else
                None
        else
            None

type private Term =
    | CellRef of Cell
    | NumberTerm of int

type private Expr =
    | NumberValue of int
    | FormulaValue of Term list

type Sheet = private SheetData of Map<Cell, Expr>

module Sheet =
    let private tryParseNumber (text: string) (allowNegative: bool) : int option =
        if isNull text || text.Length = 0 then
            None
        else
            let negative, start =
                if text.[0] = '-' then
                    if allowNegative then true, 1
                    else false, -1
                else
                    false, 0

            if start < 0 || start >= text.Length then
                None
            else
                let mutable acc = 0L
                let mutable valid = true

                for i in start .. text.Length - 1 do
                    let c = text.[i]
                    if c < '0' || c > '9' then
                        valid <- false
                    elif valid then
                        acc <- acc * 10L + int64 (int c - int '0')
                        if acc > 2147483648L then
                            valid <- false

                if not valid then
                    None
                else
                    let signed = if negative then -acc else acc
                    if signed >= -2147483648L && signed <= 2147483647L then
                        Some (int signed)
                    else
                        None

    let private tryParseTerm (text: string) : Term option =
        if isNull text || text.Length = 0 then
            None
        else
            match Cell.tryParse text with
            | Some c -> Some (CellRef c)
            | None ->
                match tryParseNumber text false with
                | Some n -> Some (NumberTerm n)
                | None -> None

    let private tryParseFormula (text: string) : Expr option =
        if isNull text || text.Length < 2 || text.[0] <> '=' then
            None
        else
            let body = text.Substring(1)
            let parts = body.Split([| '+'; |], System.StringSplitOptions.None)
            let parsed = parts |> Array.map tryParseTerm

            if parsed |> Array.forall Option.isSome then
                let terms = parsed |> Array.choose id |> List.ofArray
                Some (FormulaValue terms)
            else
                None

    let private tryParseExpr (text: string) : Expr option =
        if isNull text then
            None
        elif text.Length > 0 && text.[0] = '=' then
            tryParseFormula text
        else
            match tryParseNumber text true with
            | Some n -> Some (NumberValue n)
            | None -> None

    let private references (expr: Expr) : Cell list =
        match expr with
        | NumberValue _ -> []
        | FormulaValue terms ->
            terms
            |> List.choose (fun term ->
                match term with
                | CellRef c -> Some c
                | NumberTerm _ -> None)

    let private canReach (target: Cell) (starts: Cell list) (cells: Map<Cell, Expr>) : bool =
        let rec loop (visited: Set<Cell>) (stack: Cell list) =
            match stack with
            | [] -> false
            | current :: rest ->
                if current = target then
                    true
                elif Set.contains current visited then
                    loop visited rest
                else
                    let visited = Set.add current visited
                    let next =
                        match Map.tryFind current cells with
                        | Some expr -> references expr
                        | None -> []
                    loop visited (next @ rest)

        loop Set.empty starts

    let empty : Sheet = SheetData Map.empty

    let edit (cell: Cell) (text: string) (sheet: Sheet) : Result<Sheet, Given.Problem> =
        match tryParseExpr text with
        | None -> Error Given.Unreadable
        | Some expr ->
            let (SheetData cells) = sheet
            let refs = references expr

            if canReach cell refs cells then
                Error Given.Cycle
            else
                Ok (SheetData (Map.add cell expr cells))

    let value (cell: Cell) (sheet: Sheet) : int =
        let (SheetData cells) = sheet
        let memo = System.Collections.Generic.Dictionary<Cell, int>()

        let rec eval (c: Cell) : int =
            if memo.ContainsKey c then
                memo.[c]
            else
                let v =
                    match Map.tryFind c cells with
                    | None -> 0
                    | Some (NumberValue n) -> n
                    | Some (FormulaValue terms) ->
                        let mutable total = 0
                        for term in terms do
                            match term with
                            | NumberTerm n -> total <- total + n
                            | CellRef r -> total <- total + eval r
                        total

                memo.[c] <- v
                v

        eval cell
