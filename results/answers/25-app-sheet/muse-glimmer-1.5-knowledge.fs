module Solution

type Cell = string

type Term =
    | Ref of Cell
    | Num of int

type Content =
    | Number of int
    | Formula of Term list

let isDigit (c: char) = c >= '0' && c <= '9'

let isCell (s: string) =
    s.Length = 2
    && s.[0] >= 'A' && s.[0] <= 'Z'
    && s.[1] >= '1' && s.[1] <= '9'

let tryParseSignedNumber (s: string) : int option =
    if s.Length = 0 then
        None
    else
        let digits =
            if s.[0] = '-' then
                if s.Length = 1 then None else Some (s.Substring(1))
            else
                Some s
        match digits with
        | None -> None
        | Some d ->
            if d.Length > 0 && d |> Seq.forall isDigit then
                match System.Int32.TryParse(s) with
                | true, v -> Some v
                | _ -> None
            else
                None

let tryParseUnsignedNumber (s: string) : int option =
    if s.Length > 0 && s |> Seq.forall isDigit then
        match System.Int32.TryParse(s) with
        | true, v -> Some v
        | _ -> None
    else
        None

let tryParseContent (s: string) : Content option =
    if s.Length > 0 && s.[0] = '=' then
        if s.Length = 1 then
            None
        else
            let parts = s.Substring(1).Split('+')
            let rec loop acc (xs: string list) : Content option =
                match xs with
                | [] -> Some (Formula (List.rev acc))
                | x :: rest ->
                    if x.Length = 0 then
                        None
                    elif isCell x then
                        loop (Ref x :: acc) rest
                    else
                        match tryParseUnsignedNumber x with
                        | Some v -> loop (Num v :: acc) rest
                        | None -> None
            loop [] (List.ofArray parts)
    else
        match tryParseSignedNumber s with
        | Some v -> Some (Number v)
        | None -> None

let depsOf (content: Content) : Cell list =
    match content with
    | Number _ -> []
    | Formula terms ->
        terms
        |> List.choose (function
            | Ref c -> Some c
            | Num _ -> None)

let wouldCycle (sheet: Map<Cell, Content>) (target: Cell) (newContent: Content) : bool =
    let rec reaches (visited: Set<Cell>) (c: Cell) : bool =
        if c = target then
            true
        elif visited.Contains c then
            false
        else
            match Map.tryFind c sheet with
            | None -> false
            | Some content ->
                let visited' = visited.Add c
                depsOf content |> List.exists (reaches visited')
    depsOf newContent |> List.exists (reaches Set.empty)

let rec evalCell (sheet: Map<Cell, Content>) (c: Cell) : int =
    match Map.tryFind c sheet with
    | None -> 0
    | Some (Number v) -> v
    | Some (Formula terms) ->
        terms
        |> List.sumBy (function
            | Ref r -> evalCell sheet r
            | Num v -> v)

let process (sheet: Map<Cell, Content>) (line: string) : Content * string =
    // Reject empty lines, leading/trailing spaces, and double spaces.
    if line.Length = 0 || line.StartsWith(" ") || line.EndsWith(" ") || line.Contains("  ") then
        (sheet, "INVALID")
    else
        let tokens = line.Split(' ')
        match tokens with
        | [| "SET"; cell; contentStr |] ->
            if not (isCell cell) then
                (sheet, "INVALID")
            else
                match tryParseContent contentStr with
                | None -> (sheet, "INVALID")
                | Some content ->
                    if wouldCycle sheet cell content then
                        (sheet, "CYCLE")
                    else
                        (sheet |> Map.add cell content, "OK")
        | [| "GET"; cell |] ->
            if not (isCell cell) then
                (sheet, "INVALID")
            else
                (sheet, string (evalCell sheet cell))
        | _ -> (sheet, "INVALID")

let run (lines: string list) : string list =
    let _, replies =
        lines
        |> List.fold
            (fun (sheet, acc) line ->
                let sheet', reply = process sheet line
                (sheet', reply :: acc))
            (Map.empty, [])
    List.rev replies
