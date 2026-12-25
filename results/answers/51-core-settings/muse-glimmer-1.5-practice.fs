module Solution

open Given

let rec mergeMaps (path: string list) (orig: Map<string, Node>) (mine: Map<string, Node>) (theirs: Map<string, Node>) : Map<string, Node> * Conflict list =
    let keys =
        [ orig; mine; theirs ]
        |> List.collect (fun m -> Map.toList m |> List.map fst)
        |> List.distinct
        |> List.sortWith (fun a b -> System.String.CompareOrdinal(a, b))

    let rec loop (remaining: string list) (entriesRev: (string * Node) list) (conflictsRev: Conflict list) : Map<string, Node> * Conflict list =
        match remaining with
        | [] -> Map.ofList (List.rev entriesRev), List.rev conflictsRev
        | key :: rest ->
            let o = Map.tryFind key orig
            let m = Map.tryFind key mine
            let t = Map.tryFind key theirs
            if m = t then
                match m with
                | Some node -> loop rest ((key, node) :: entriesRev) conflictsRev
                | None -> loop rest entriesRev conflictsRev
            elif m = o then
                match t with
                | Some node -> loop rest ((key, node) :: entriesRev) conflictsRev
                | None -> loop rest entriesRev conflictsRev
            elif t = o then
                match m with
                | Some node -> loop rest ((key, node) :: entriesRev) conflictsRev
                | None -> loop rest entriesRev conflictsRev
            else
                match m, t with
                | Some (Group mg), Some (Group tg) ->
                    let og =
                        match o with
                        | Some (Group g) -> g
                        | _ -> Map.empty<string, Node>
                    let mergedSub, subConflicts = mergeMaps (path @ [ key ]) og mg tg
                    if List.isEmpty subConflicts then
                        loop rest ((key, Group mergedSub) :: entriesRev) conflictsRev
                    else
                        loop rest entriesRev (List.rev subConflicts @ conflictsRev)
                | _ ->
                    let conflict = { Path = path @ [ key ]; Mine = m; Theirs = t }
                    loop rest entriesRev (conflict :: conflictsRev)

    loop keys [] []

let merge (original: Map<string, Node>) (mine: Map<string, Node>) (theirs: Map<string, Node>) : Result<Map<string, Node>, Conflict list> =
    let merged, conflicts = mergeMaps [] original mine theirs
    if List.isEmpty conflicts then Ok merged else Error conflicts
