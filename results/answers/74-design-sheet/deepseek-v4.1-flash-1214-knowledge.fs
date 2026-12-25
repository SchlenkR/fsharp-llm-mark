module Solution

open Given

type Cell = private CellRepr of int

module Cell =
    let tryParse (text: string) : Cell option =
        if isNull text || text.Length <> 2 then
            None
        else
            let letter = text.[0]
            let digit = text.[1]
            if letter >= 'A' && letter <= 'Z' && digit >= '1' && digit <= '9' then
                let index = (int letter - int 'A') * 9 + (int digit - int '1')
                Some (CellRepr index)
            else
                None

type private Term =
    | CellRef of int
    | Literal of int

type private Content =
    | Number of int
    | Formula of Term list

type Sheet = private SheetRepr of Map<int, Content>

module Sheet =
    let private tryParseNumber (text: string) : int option =
        if isNull text || text.Length = 0 then
            None
        else
            let start = if text.[0] = '-' then 1 else 0
            if start >= text.Length then
                None
            else
                let mutable valid = true
                for i in start .. text.Length - 1 do
                    let c = text.[i]
                    if c < '0' || c > '9' then
                        valid <- false
                if not valid then
                    None
                else
                    let mutable value = 0
                    if System.Int32.TryParse(text, &value) then
                        Some value
                    else
                        None

    let private tryParseFormula (text: string) : Content option =
        if isNull text || text.Length = 0 || text.[0] <> '=' then
            None
        else
            let body = text.Substring(1)
            if body.Length = 0 then
                None
            else
                let parts = body.Split([| '+' |])
                let mutable terms = []
                let mutable valid = true
                for part in parts do
                    if valid then
                        match Cell.tryParse part with
                        | Some (CellRepr index) ->
                            terms <- CellRef index :: terms
                        | None ->
                            if part.Length > 0 && part.[0] <> '-' then
                                match tryParseNumber part with
                                | Some value -> terms <- Literal value :: terms
                                | None -> valid <- false
                            else
                                valid <- false
                if valid && not (List.isEmpty terms) then
                    Some (Formula (List.rev terms))
                else
                    None

    let private parseText (text: string) : Result<Content, Problem> =
        if isNull text then
            Error Unreadable
        elif text.Length > 0 && text.[0] = '=' then
            match tryParseFormula text with
            | Some content -> Ok content
            | None -> Error Unreadable
        else
            match tryParseNumber text with
            | Some value -> Ok (Number value)
            | None -> Error Unreadable

    let empty : Sheet = SheetRepr Map.empty

    let edit (cell: Cell) (text: string) (sheet: Sheet) : Result<Sheet, Problem> =
        let (CellRepr index) = cell
        let (SheetRepr cells) = sheet
        match parseText text with
        | Error problem -> Error problem
        | Ok content ->
            let dependencies =
                match content with
                | Number _ -> []
                | Formula terms ->
                    terms
                    |> List.choose (function
                        | CellRef i -> Some i
                        | Literal _ -> None)

            let rec reaches (target: int) (visited: Set<int>) (current: int) : bool =
                if current = target then
                    true
                elif Set.contains current visited then
                    false
                else
                    match Map.tryFind current cells with
                    | Some (Formula terms) ->
                        let nextVisited = Set.add current visited
                        terms
                        |> List.exists (function
                            | CellRef i -> reaches target nextVisited i
                            | Literal _ -> false)
                    | _ -> false

            let hasCycle =
                dependencies
                |> List.exists (fun dependency -> reaches index Set.empty dependency)

            if hasCycle then
                Error Cycle
            else
                Ok (SheetRepr (Map.add index content cells))

    let value (cell: Cell) (sheet: Sheet) : int =
        let (CellRepr index) = cell
        let (SheetRepr cells) = sheet

        let rec evaluate (visited: Set<int>) (current: int) : int =
            if Set.contains current visited then
                0
            else
                match Map.tryFind current cells with
                | None -> 0
                | Some (Number n) -> n
                | Some (Formula terms) ->
                    let nextVisited = Set.add current visited
                    terms
                    |> List.sumBy (function
                        | Literal n -> n
                        | CellRef i -> evaluate nextVisited i)

        evaluate Set.empty index
