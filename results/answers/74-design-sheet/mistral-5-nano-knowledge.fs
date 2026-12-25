module Solution

open Given

type Cell = private
    | MkCell of int

type private Term =
    | Reference of int
    | Literal of int

type private Content =
    | Number of int
    | Formula of Term list

[<NoComparison>]
type Sheet = private
    | MkSheet of Map<int, Content>

module Cell =
    let tryParse (text: string) : Cell option =
        if isNull text || text.Length <> 2 then
            None
        else
            let letter = text.[0]
            let digit = text.[1]
            if letter >= 'A' && letter <= 'Z' && digit >= '1' && digit <= '9' then
                let code = (int letter - int 'A') * 9 + (int digit - int '1')
                Some (MkCell code)
            else
                None

module Sheet =
    let private cellKey (cell: Cell) : int =
        match cell with
        | MkCell code -> code

    let private cellsOf (sheet: Sheet) : Map<int, Content> =
        match sheet with
        | MkSheet cells -> cells

    let private parseNumber (text: string) (allowMinus: bool) : int option =
        if isNull text || text.Length = 0 then
            None
        else
            let negative = allowMinus && text.[0] = '-'
            let first = if negative then 1 else 0
            if first = text.Length then
                None
            else
                let limit = if negative then 2147483648L else 2147483647L
                let mutable value = 0L
                let mutable valid = true
                for i = first to text.Length - 1 do
                    if valid then
                        let c = text.[i]
                        if c < '0' || c > '9' then
                            valid <- false
                        else
                            let digit = int64 (int c - int '0')
                            if value > (limit - digit) / 10L then
                                valid <- false
                            else
                                value <- value * 10L + digit
                if not valid then
                    None
                elif negative && value = 2147483648L then
                    Some (System.Int32.MinValue)
                elif negative then
                    Some (-(int value))
                else
                    Some (int value)

    let private parseTerm (term: string) : Term option =
        match Cell.tryParse term with
        | Some cell -> Some (Reference (cellKey cell))
        | None ->
            match parseNumber term false with
            | Some number -> Some (Literal number)
            | None -> None

    let private parseContent (text: string) : Content option =
        if isNull text then
            None
        elif text.Length > 0 && text.[0] = '=' then
            let body = text.Substring(1)
            let mutable start = 0
            let mutable index = 0
            let mutable terms: Term list = []
            let mutable valid = true
            while valid && index < body.Length do
                if body.[index] = '+' then
                    match parseTerm (body.Substring(start, index - start)) with
                    | Some term -> terms <- term :: terms
                    | None -> valid <- false
                    start <- index + 1
                index <- index + 1
            if valid then
                match parseTerm (body.Substring(start, body.Length - start)) with
                | Some term -> Some (Formula (List.rev (term :: terms)))
                | None -> None
            else
                None
        else
            parseNumber text true
            |> Option.map (fun number -> Number number)

    let private dependencies (content: Content) : int list =
        match content with
        | Number _ -> []
        | Formula terms ->
            terms
            |> List.choose (fun term ->
                match term with
                | Reference code -> Some code
                | Literal _ -> None)

    let private wouldCycle (target: int) (cells: Map<int, Content>) (content: Content) : bool =
        let mutable visited = Set.empty<int>
        let rec visit (current: int) : bool =
            if current = target then
                true
            elif Set.contains current visited then
                false
            else
                visited <- Set.add current visited
                match Map.tryFind current cells with
                | None -> false
                | Some currentContent ->
                    dependencies currentContent
                    |> List.exists visit
        dependencies content
        |> List.exists visit

    let empty : Sheet =
        MkSheet Map.empty

    let edit (cell: Cell) (text: string) (sheet: Sheet) : Result<Sheet, Problem> =
        match parseContent text with
        | None ->
            Error Unreadable
        | Some content ->
            let target = cellKey cell
            let cells = cellsOf sheet
            if wouldCycle target cells content then
                Error Cycle
            else
                Ok (MkSheet (Map.add target content cells))

    let value (cell: Cell) (sheet: Sheet) : int =
        let target = cellKey cell
        let cells = cellsOf sheet
        let mutable cache = Map.empty<int, int64>
        let rec evaluate (visiting: Set<int>) (current: int) : int64 =
            match Map.tryFind current cache with
            | Some cached -> cached
            | None ->
                if Set.contains current visiting then
                    0L
                else
                    let result =
                        match Map.tryFind current cells with
                        | None -> 0L
                        | Some (Number number) -> int64 number
                        | Some (Formula terms) ->
                            let visiting = Set.add current visiting
                            terms
                            |> List.fold (fun total term ->
                                let termValue =
                                    match term with
                                    | Literal number -> int64 number
                                    | Reference reference -> evaluate visiting reference
                                total + termValue) 0L
                    cache <- Map.add current result cache
                    result
        int (evaluate Set.empty target)
