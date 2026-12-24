module Solution

type private Term =
    | CellRef of string
    | Num of int64

type private Content =
    | Number of int64
    | Formula of Term list

let private isCell (s: string) =
    s.Length = 2 && s.[0] >= 'A' && s.[0] <= 'Z' && s.[1] >= '1' && s.[1] <= '9'

let private isDigits (s: string) =
    s.Length > 0 && Seq.forall (fun c -> c >= '0' && c <= '9') s

let private tryParseInt32Digits (s: string) : int64 option =
    if isDigits s then
        match System.Int64.TryParse(s) with
        | true, v when v <= 2147483647L -> Some v
        | _ -> None
    else None

let private parseNumber (s: string) : int64 option =
    if s.StartsWith("-") then
        let rest = s.Substring(1)
        tryParseInt32Digits rest |> Option.map (~-)
    else
        tryParseInt32Digits s

let private parseContent (s: string) : Content option =
    if s.StartsWith("=") then
        let body = s.Substring(1)
        if body.Length = 0 then None
        else
            let parts: string array = body.Split('+')
            if Seq.exists (fun (p: string) -> p.Length = 0) parts then None
            else
                let rec loop (acc: Term list) (parts: string list) =
                    match parts with
                    | [] -> Some (List.rev acc)
                    | p :: rest ->
                        if isCell p then loop (CellRef p :: acc) rest
                        elif isDigits p then
                            match tryParseInt32Digits p with
                            | Some v -> loop (Num v :: acc) rest
                            | None -> None
                        else None
                loop ([] : Term list) (List.ofArray parts) |> Option.map Formula
    else
        parseNumber s |> Option.map Number

let private depsOf (content: Content) : string list =
    match content with
    | Number _ -> []
    | Formula terms -> terms |> List.choose (function CellRef c -> Some c | Num _ -> None)

let private reaches (sheet: Map<string, Content>) (start: string list) (target: string) : bool =
    let rec dfs visited stack =
        match stack with
        | [] -> false
        | c :: rest ->
            if c = target then true
            elif Set.contains c visited then dfs visited rest
            else
                let visited' = Set.add c visited
                match Map.tryFind c sheet with
                | Some content -> dfs visited' (depsOf content @ rest)
                | None -> dfs visited' rest
    dfs Set.empty start

let private evalCell (sheet: Map<string, Content>) (cell: string) : int64 =
    let rec eval visited c =
        match Map.tryFind c sheet with
        | None -> 0L
        | Some (Number v) -> v
        | Some (Formula terms) ->
            terms
            |> List.sumBy (function
                | Num v -> v
                | CellRef r -> eval visited r)
    eval Set.empty cell

let run (lines: string list) : string list =
    let rec loop sheet lines acc =
        match lines with
        | [] -> List.rev acc
        | line :: rest ->
            // Tokens separated by exactly one space: reject empty, leading/trailing, double spaces
            let invalid = line = "" || line.StartsWith(" ") || line.EndsWith(" ") || line.Contains("  ")
            if invalid then
                loop sheet rest ("INVALID" :: acc)
            else
                let tokens = line.Split(' ')
                match tokens with
                | [| "GET"; cell |] when isCell cell ->
                    loop sheet rest (string (evalCell sheet cell) :: acc)
                | [| "SET"; cell; contentStr |] when isCell cell ->
                    match parseContent contentStr with
                    | None -> loop sheet rest ("INVALID" :: acc)
                    | Some content ->
                        if reaches sheet (depsOf content) cell then
                            loop sheet rest ("CYCLE" :: acc)
                        else
                            loop (Map.add cell content sheet) rest ("OK" :: acc)
                | _ -> loop sheet rest ("INVALID" :: acc)
    loop Map.empty lines []
