module Solution

type private Term =
    | Reference of string
    | Literal of int

type private Content =
    | Number of int
    | Formula of Term list

type private Sheet = Map<string, Content>

let private parseCell (text: string) =
    if text.Length = 2
       && text.[0] >= 'A' && text.[0] <= 'Z'
       && text.[1] >= '1' && text.[1] <= '9' then
        Some text
    else
        None

let private isDigits (text: string) =
    text.Length > 0
    && Seq.forall (fun c -> c >= '0' && c <= '9') text

let private tryParseUnsigned (text: string) =
    if isDigits text then
        let mutable value = 0
        if System.Int32.TryParse(text, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, &value) then
            Some value
        else
            None
    else
        None

let private parseNumber (text: string) =
    let valid =
        if text.Length > 0 && text.[0] = '-' then
            isDigits (text.Substring(1))
        else
            isDigits text

    if valid then
        let mutable value = 0
        if System.Int32.TryParse(text, System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture, &value) then
            Some value
        else
            None
    else
        None

let private parseTerm (text: string) =
    match parseCell text with
    | Some cell -> Some (Reference cell)
    | None ->
        match tryParseUnsigned text with
        | Some number -> Some (Literal number)
        | None -> None

let private parseFormula (body: string) =
    let terms = body.Split([| '+' |], System.StringSplitOptions.None)

    let rec loop remaining acc =
        match remaining with
        | [] -> Some (List.rev acc)
        | term :: rest ->
            match parseTerm term with
            | Some parsedTerm -> loop rest (parsedTerm :: acc)
            | None -> None

    loop (List.ofArray terms) []

let private parseContent (text: string) =
    match parseNumber text with
    | Some number -> Some (Number number)
    | None ->
        if text.Length > 0 && text.[0] = '=' then
            parseFormula (text.Substring(1))
        else
            None

let private createsCycle (sheet: Sheet) (cell: string) =
    let rec reachesTarget visited current =
        if current = cell then
            true
        elif Set.contains current visited then
            false
        else
            let visited = Set.add current visited
            match Map.tryFind current sheet with
            | Some (Formula terms) ->
                terms
                |> List.exists (fun term ->
                    match term with
                    | Reference next -> reachesTarget visited next
                    | Literal _ -> false)
            | _ -> false

    match Map.tryFind cell sheet with
    | Some (Formula terms) ->
        terms
        |> List.exists (fun term ->
            match term with
            | Reference next -> reachesTarget Set.empty next
            | Literal _ -> false)
    | _ -> false

let private evaluate (sheet: Sheet) (cell: string) =
    let rec valueOf current =
        match Map.tryFind current sheet with
        | Some (Number number) -> number
        | Some (Formula terms) ->
            terms
            |> List.sumBy (fun term ->
                match term with
                | Reference next -> valueOf next
                | Literal number -> number)
        | None -> 0

    valueOf cell

let run (lines: string list) : string list =
    let rec loop remaining sheet replies =
        match remaining with
        | [] -> List.revert replies
        | line :: rest ->
            let tokens = line.Split([| ' ' |], System.StringSplitOptions.None)
            let reply, nextSheet =
                match tokens with
                | [| "SET"; cellText; contentText |] ->
                    match parseCell cellText, parseContent contentText with
                    | Some cell, Some content ->
                        let candidate = Map.add cell content sheet
                        if createsCycle candidate cell then
                            "CYCLE", sheet
                        else
                            "OK", candidate
                    | _ -> "INVALID", sheet
                | [| "GET"; cellText |] ->
                    match parseCell cellText with
                    | Some cell -> string (evaluate sheet cell), sheet
                    | None -> "INVALID", sheet
                | _ -> "INVALID", sheet

            loop rest nextSheet (reply :: replies)

    loop lines Map.empty []
