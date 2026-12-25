module Solution

open Given

type Cell = private Cell of int

module Cell =
    let tryParse (text: string) : Cell option =
        if String.IsNullOrEmpty text || text.Length <> 2 then
            None
        else
            let letter = text.[0]
            let digit = text.[1]
            if letter >= 'A' && letter <= 'Z' && digit >= '1' && digit <= '9' then
                Some (Cell (int letter * 10 + int digit))
            else
                None

type private Term =
    | Ref of Cell
    | Literal of int

type private Content =
    | Number of int
    | Formula of Term list

type Sheet = private Sheet of Map<Cell, Content>

module Sheet =
    let private tryParseUnsigned (text: string) : int option =
        if String.IsNullOrEmpty text then
            None
        else
            let rec loop (i: int) (acc: int64) : int option =
                if i >= text.Length then
                    Some (int acc)
                else
                    let c = text.[i]
                    if c >= '0' && c <= '9' then
                        let acc' = acc * 10L + int64 (int c - int '0')
                        if acc' > int64 Int32.MaxValue then None else loop (i + 1) acc'
                    else
                        None
            loop 0 0L

    let private tryParseSigned (text: string) : int option =
        if String.IsNullOrEmpty text then
            None
        elif text.[0] = '-' then
            if text.Length = 1 then
                None
            else
                let rec loop (i: int) (acc: int64) : int option =
                    if i >= text.Length then
                        if acc = 2147483648L then Some Int32.MinValue else Some (-int acc)
                    else
                        let c = text.[i]
                        if c >= '0' && c <= '9' then
                            let acc' = acc * 10L + int64 (int c - int '0')
                            if acc' > 2147483648L then None else loop (i + 1) acc'
                        else
                            None
                loop 1 0L
        else
            tryParseUnsigned text

    let private tryParseFormula (text: string) : Content option =
        if text.Length < 2 then
            None
        else
            let body = text.Substring 1
            if String.IsNullOrEmpty body then
                None
            else
                let termsText = body.Split([| '+' |])
                let parseTerm (termText: string) : Term option =
                    match Cell.tryParse termText with
                    | Some cell -> Some (Ref cell)
                    | None ->
                        match tryParseUnsigned termText with
                        | Some n -> Some (Literal n)
                        | None -> None
                let rec loop (i: int) (acc: Term list) : Term list option =
                    if i >= termsText.Length then
                        Some (List.rev acc)
                    else
                        match parseTerm termsText.[i] with
                        | Some term -> loop (i + 1) (term :: acc)
                        | None -> None
                match loop 0 [] with
                | Some terms -> Some (Formula terms)
                | None -> None

    let private tryParseContent (text: string) : Content option =
        if String.IsNullOrEmpty text then
            None
        elif text.[0] = '=' then
            tryParseFormula text
        else
            match tryParseSigned text with
            | Some n -> Some (Number n)
            | None -> None

    let private hasCycle (target: Cell) (content: Content) (entries: Map<Cell, Content>) : bool =
        match content with
        | Number _ -> false
        | Formula terms ->
            let initial =
                terms
                |> List.choose (fun term ->
                    match term with
                    | Ref c -> Some c
                    | Literal _ -> None)
            let rec loop (visited: Set<Cell>) (stack: Cell list) : bool =
                match stack with
                | [] -> false
                | c :: rest ->
                    if c = target then
                        true
                    elif Set.contains c visited then
                        loop visited rest
                    else
                        let visited' = Set.add c visited
                        match Map.tryFind c entries with
                        | Some (Formula nextTerms) ->
                            let nextRefs =
                                nextTerms
                                |> List.choose (fun term ->
                                    match term with
                                    | Ref c' -> Some c'
                                    | Literal _ -> None)
                            loop visited' (nextRefs @ rest)
                        | _ -> loop visited' rest
            loop Set.empty initial

    let empty : Sheet = Sheet Map.empty

    let edit (cell: Cell) (text: string) (sheet: Sheet) : Result<Sheet, Problem> =
        match tryParseContent text with
        | None -> Error Unreadable
        | Some content ->
            let (Sheet entries) = sheet
            if hasCycle cell content entries then
                Error Cycle
            else
                Ok (Sheet (Map.add cell content entries))

    let value (cell: Cell) (sheet: Sheet) : int =
        let (Sheet entries) = sheet
        let cache = System.Collections.Generic.Dictionary<Cell, int>()
        let rec eval (c: Cell) : int =
            if cache.ContainsKey c then
                cache.[c]
            else
                let result =
                    match Map.tryFind c entries with
                    | None -> 0
                    | Some (Number n) -> n
                    | Some (Formula terms) ->
                        terms |> List.fold (fun acc term -> unchecked (acc + evalTerm term)) 0
                cache.[c] <- result
                result
        and evalTerm (term: Term) : int =
            match term with
            | Ref c -> eval c
            | Literal n -> n
        eval cell
