module Solution

open System
open System.Collections.Generic

// ---- Parsing helpers ----

let private isCell (s: string) =
    s.Length = 2 && Char.IsUpper(s.[0]) && s.[1] >= '1' && s.[1] <= '9'

let private isDigits (s: string) =
    s.Length > 0 && s.ToCharArray() |> Array.forall Char.IsDigit

/// Optional minus sign followed by one or more digits; fits into int32.
let private parseSigned (s: string) =
    let digits = if s.StartsWith "-" then s.Substring 1 else s
    if isDigits digits then
        match Int32.TryParse(s) with
        | true, v -> Some v
        | _ -> None
    else
        None

/// Unsigned digits only; fits into int32.
let private parseUnsigned (s: string) =
    if isDigits s then
        match Int32.TryParse(s) with
        | true, v -> Some v
        | _ -> None
    else
        None

// ---- Domain types ----

type private Term =
    | CellRef of string
    | Literal of int

type private Content =
    | Number of int
    | Formula of Term list

// ---- Sheet operations ----

let private depsOfContent (content: Content) : Set<string> =
    match content with
    | Number _ -> Set.empty
    | Formula terms ->
        terms
        |> List.choose (function CellRef c -> Some c | Literal _ -> None)
        |> Set.ofList

let private parseContent (text: string) : Content option =
    if text.StartsWith "=" then
        let body = text.Substring 1
        if body.Length = 0 then None
        else
            let parts = body.Split '+'
            let rec go i acc =
                if i >= parts.Length then Some (List.rev acc)
                else
                    let p = parts.[i]
                    if isCell p then go (i + 1) (CellRef p :: acc)
                    else
                        match parseUnsigned p with
                        | Some n -> go (i + 1) (Literal n :: acc)
                        | None -> None
            go 0 [] |> Option.map Formula
    else
        parseSigned text |> Option.map Number

/// True if `target` is reachable from `frontier` following formula dependencies.
let rec private reaches (target: string) (visited: Set<string>) (frontier: Set<string>) (sheet: Map<string, Content>) =
    if Set.contains target frontier then true
    elif Set.isEmpty frontier then false
    else
        let c = Set.minElement frontier
        let rest = Set.remove c frontier
        if Set.contains c visited then
            reaches target visited rest sheet
        else
            let deps =
                match Map.tryFind c sheet with
                | Some content -> depsOfContent content
                | None -> Set.empty
            reaches target (Set.add c visited) (Set.union rest deps) sheet

let private createsCycle (sheet: Map<string, Content>) (target: string) (newDeps: Set<string>) =
    reaches target Set.empty newDeps sheet

let rec private eval (sheet: Map<string, Content>) (cell: string) : int =
    match Map.tryFind cell sheet with
    | None -> 0
    | Some (Number n) -> n
    | Some (Formula terms) ->
        terms
        |> List.sumBy (fun t ->
            match t with
            | CellRef c -> eval sheet c
            | Literal n -> n)

let private exec (sheet: Map<string, Content>) (tokens: string array) : string * Map<string, Content> =
    match tokens with
    | [| "GET"; c |] when isCell c ->
        (string (eval sheet c), sheet)
    | [| "SET"; c; content |] when isCell c ->
        match parseContent content with
        | None -> ("INVALID", sheet)
        | Some cont ->
            let newDeps = depsOfContent cont
            if createsCycle sheet c newDeps then
                ("CYCLE", sheet)
            else
                ("OK", Map.add c cont sheet)
    | _ -> ("INVALID", sheet)

/// Runs a list of command lines against a fresh empty sheet,
/// returning one reply string per line.
let run (lines: string list) : string list =
    let rec loop (sheet: Map<string, Content>) (remaining: string list) (acc: string list) =
        match remaining with
        | [] -> List.rev acc
        | line :: rest ->
            let reply, sheet' = exec sheet (line.Split ' ')
            loop sheet' rest (reply :: acc)
    loop Map.empty lines []
