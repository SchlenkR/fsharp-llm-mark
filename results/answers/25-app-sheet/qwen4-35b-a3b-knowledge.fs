module Solution

type private Term =
    | CellRef of string
    | Lit of int

type private Content =
    | Num of int
    | Formula of Term list

let private isDigit (c: char) = c >= '0' && c <= '9'

let private isCell (s: string) =
    s.Length = 2 && s.[0] >= 'A' && s.[0] <= 'Z' && s.[1] >= '1' && s.[1] <= '9'

let private parseUInt (s: string) : int option =
    if s.Length > 0 && s.Length <= 10 && (s |> Seq.forall isDigit) then
        let mutable acc = 0
        let mutable overflow = false
        for c in s do
            acc <- acc * 10 + (int c - 48)
            if acc > 2147483647 then overflow <- true
        if overflow then None else Some acc
    else
        None

let private parseInt (s: string) : int option =
    if s.Length > 0 && s.[0] = '-' then parseUInt (s.Substring 1) else parseUInt s

let private parseTerm (s: string) : Term option =
    if isCell s then Some (CellRef s) else parseUInt s |> Option.map Lit

let private rec parseTerms (parts: string list) (acc: Term list) : Term list option =
    match parts with
    | [] -> Some (List.rev acc)
    | p :: rest ->
        match parseTerm p with
        | Some t -> parseTerms rest (t :: acc)
        | None -> None

let private parseContent (s: string) : Content option =
    if s.StartsWith "=" then
        parseTerms (s.Substring(1).Split '+' |> Array.toList) [] |> Option.map Formula
    else
        parseInt s |> Option.map Num

let private depsOf (sheet: Map<string, Content>) (cell: string) : string list =
    match Map.tryFind cell sheet with
    | Some (Formula terms) ->
        terms |> List.choose (function CellRef c -> Some c | Lit _ -> None)
    | _ -> []

let rec private eval (sheet: Map<string, Content>) (cell: string) : int =
    match Map.tryFind cell sheet with
    | None -> 0
    | Some (Num n) -> n
    | Some (Formula terms) ->
        terms
        |> List.sumBy (fun t ->
            match t with
            | CellRef c -> eval sheet c
            | Lit n -> n)

let rec private reachesTarget
    (sheet: Map<string, Content>)
    (cell: string)
    (target: string)
    (visited: Set<string>)
    : bool =
    depsOf sheet cell
    |> List.exists (fun d ->
        d = target
        || (not (Set.contains d visited) && reachesTarget sheet d target (visited.Add d)))

let private wouldCycle (sheet: Map<string, Content>) (target: string) (content: Content) : bool =
    match content with
    | Num _ -> false
    | Formula terms ->
        terms
        |> List.exists (fun t ->
            match t with
            | CellRef c -> c = target || reachesTarget sheet c target Set.empty
            | Lit _ -> false)

let private applyLine (line: string) (sheet: Map<string, Content>) : string * Map<string, Content> =
    match line.Split ' ' with
    | [| "GET"; cell |] when isCell cell ->
        (string (eval sheet cell), sheet)
    | [| "SET"; cell; content |] when isCell cell ->
        match parseContent content with
        | Some c ->
            if wouldCycle sheet cell c then ("CYCLE", sheet)
            else ("OK", Map.add cell c sheet)
        | None -> ("INVALID", sheet)
    | _ -> ("INVALID", sheet)

let run (lines: string list) : string list =
    let _, results =
        ((Map.empty<string, Content>, []), lines)
        ||> List.fold (fun (sheet, acc) line ->
            let reply, sheet' = applyLine line sheet
            sheet', reply :: acc)
    List.rev results
