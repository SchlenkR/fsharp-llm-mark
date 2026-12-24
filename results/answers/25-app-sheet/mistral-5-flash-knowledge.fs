module Solution

open System
open System.Collections.Generic
open System.Globalization

type private Term =
    | CellRef of string
    | Number of int

type private Content =
    | Literal of int
    | Formula of Term list

let private isCell (value: string) =
    not (String.IsNullOrEmpty value)
    && value.Length = 2
    && value.[0] >= 'A'
    && value.[0] <= 'Z'
    && value.[1] >= '1'
    && value.[1] <= '9'

let private tryParseNumber allowMinus (text: string) =
    if String.IsNullOrEmpty text then
        None
    else
        let digits =
            if allowMinus && text.[0] = '-' then
                text.Substring 1
            else
                text

        let allDigits =
            digits |> Seq.forall (fun c -> c >= '0' && c <= '9')

        if digits.Length = 0 || not allDigits then
            None
        else
            match Int32.TryParse(
                    text,
                    NumberStyles.AllowLeadingSign,
                    CultureInfo.InvariantCulture) with
            | true, value -> Some value
            | _ -> None

let private tryParseTerm text =
    if isCell text then
        Some (CellRef text)
    else
        tryParseNumber false text |> Option.map Number

let private tryParseContent (content: string) =
    if not (String.IsNullOrEmpty content) && content.[0] = '=' then
        let parts =
            content.Substring(1).Split([| '+' |], StringSplitOptions.None)

        let rec parseTerms acc terms =
            match terms with
            | [] -> Some (Formula (List.rev acc))
            | term :: rest ->
                match tryParseTerm term with
                | Some parsed -> parseTerms (parsed :: acc) rest
                | None -> None

        parseTerms [] (Array.toList parts)
    else
        tryParseNumber true content |> Option.map Literal

let private createsCycle target content sheet =
    let mutable visited = Set.empty

    let rec reachesTarget cell =
        if cell = target then
            true
        elif Set.contains cell visited then
            false
        else
            visited <- Set.add cell visited

            match Map.tryFind cell sheet with
            | Some (Formula terms) ->
                terms
                |> List.exists (function
                    | CellRef referenced -> reachesTarget referenced
                    | Number _ -> false)
            | _ -> false

    match content with
    | Literal _ -> false
    | Formula terms ->
        terms
        |> List.exists (function
            | CellRef referenced -> reachesTarget referenced
            | Number _ -> false)

let private evaluateCell sheet cell =
    let cache = Dictionary<string, int>()

    let rec eval current =
        match cache.TryGetValue current with
        | true, value -> value
        | _ ->
            let value =
                match Map.tryFind current sheet with
                | None -> 0
                | Some (Literal number) -> number
                | Some (Formula terms) ->
                    terms
                    |> List.sumBy (fun term ->
                        match term with
                        | Number number -> number
                        | CellRef referenced -> eval referenced)

            cache.[current] <- value
            value

    eval cell

let run (commands: string list) : string list =
    let mutable sheet = Map.empty<string, Content>

    commands
    |> List.map (fun line ->
        if isNull line then
            "INVALID"
        else
            match line.Split([| ' ' |], StringSplitOptions.None) with
            | [| "SET"; cell; content |] when isCell cell ->
                match tryParseContent content with
                | None -> "INVALID"
                | Some parsed ->
                    if createsCycle cell parsed sheet then
                        "CYCLE"
                    else
                        sheet <- Map.add cell parsed sheet
                        "OK"
            | [| "GET"; cell |] when isCell cell ->
                (evaluateCell sheet cell).ToString(CultureInfo.InvariantCulture)
            | _ -> "INVALID")
