module Solution

type Cell = char * int

let parseCell (s: string) =
    if s.Length = 2 && s[0] >= 'A' && s[0] <= 'Z' && s[1] >= '1' && s[1] <= '9' then
        Some (s[0], int s[1] - 48)
    else None

let parseNumber (s: string) =
    match System.Int32.TryParse(s) with
    | true, n -> Some n
    | _ -> None

let parseFormula (s: string) =
    if s.Length > 1 && s[0] = '=' then
        let terms = s.Substring(1).Split('+')
        if terms.Length = 0 || Array.contains "" terms then None
        else
            let ok, refs =
                terms |> Array.map (fun t ->
                    match parseCell t with
                    | Some c -> true, Some c
                    | None ->
                        match parseNumber t with
                        | Some _ -> true, None
                        | None -> false, None)
                |> Array.unzip
            if Array.forall id ok then Some (Array.choose id refs |> Array.toList)
            else None
    else None

type Content =
    | Num of int
    | Formula of Cell list

let eval (contents: Map<Cell, Content>) (cell: Cell) : int =
    let rec visit (c: Cell) (seen: Set<Cell>) =
        if Set.contains c seen then 0
        else
            match Map.tryFind c contents with
            | None -> 0
            | Some (Num n) -> n
            | Some (Formula refs) ->
                let s' = Set.add c seen
                refs |> List.sumBy (fun r -> visit r s')
    visit cell Set.empty

let createsCycle (contents: Map<Cell, Content>) (cell: Cell) (refs: Cell list) =
    // would adding cell -> refs create a cycle? i.e. is cell reachable from any ref
    let rec reach (c: Cell) (seen: Set<Cell>) =
        if c = cell then true
        elif Set.contains c seen then false
        else
            let s' = Set.add c seen
            match Map.tryFind c contents with
            | Some (Formula rs) -> rs |> List.exists (fun r -> reach r s')
            | _ -> false
    refs |> List.exists (fun r -> reach r Set.empty)

let run (lines: string list) : string list =
    let step (contents: Map<Cell, Content>) (line: string) =
        let parts = line.Split(' ')
        match parts with
        | [| "SET"; cellStr; content |] ->
            match parseCell cellStr with
            | None -> (contents, "INVALID")
            | Some cell ->
                match parseNumber content with
                | Some n -> (Map.add cell (Num n) contents, "OK")
                | None ->
                    match parseFormula content with
                    | Some refs ->
                        if createsCycle contents cell refs then (contents, "CYCLE")
                        else (Map.add cell (Formula refs) contents, "OK")
                    | None -> (contents, "INVALID")
        | [| "GET"; cellStr |] ->
            match parseCell cellStr with
            | None -> (contents, "INVALID")
            | Some cell -> (contents, eval contents cell |> string)
        | _ -> (contents, "INVALID")

    let _, replies = List.mapFold step Map.empty lines
    replies
