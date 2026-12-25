module Solution

open Given

/// Compares two paths name by name, using ordinal string comparison.
let comparePaths (path1: string list) (path2: string list) : int =
    let rec loop xs ys =
        match xs, ys with
        | [], [] -> 0
        | [], _ -> -1
        | _, [] -> 1
        | x :: xs', y :: ys' ->
            let c = System.String.CompareOrdinal(x, y)
            if c <> 0 then c else loop xs' ys'
    loop path1 path2

/// Merges two versions of one group against the original version of that group.
/// Returns the merged group together with the conflicts found, in traversal order.
let rec mergeMaps
    (path: string list)
    (original: Map<string, Node>)
    (mine: Map<string, Node>)
    (theirs: Map<string, Node>)
    : Map<string, Node> * Conflict list =

    // Every name that either side still has. A name that both sides removed
    // needs no work: agreeing on a removal leaves nothing behind.
    let names =
        (Map.toList mine @ Map.toList theirs)
        |> List.map fst
        |> Set.ofList
        |> Set.toList

    let step (merged: Map<string, Node>, conflicts: Conflict list) (name: string) =
        let o = original.TryFind name
        let m = mine.TryFind name
        let t = theirs.TryFind name

        let keep node =
            match node with
            | Some n -> Map.add name n merged
            | None -> merged

        if m = t then
            // Both sides agree: that is the result, removals included.
            (keep m, conflicts)
        elif m = o then
            // Only their side differs from the original: their version counts.
            (keep t, conflicts)
        elif t = o then
            // Only my side differs from the original: my version counts.
            (keep m, conflicts)
        else
            // Both sides differ from the original and from each other.
            match m, t with
            | Some (Group mineGroup), Some (Group theirGroup) ->
                // Both have a group there: merge the groups by the same rules.
                // An original that has no group there counts as an empty group.
                let originalGroup =
                    match o with
                    | Some (Group g) -> g
                    | _ -> Map.empty
                let mergedGroup, nested = mergeMaps (path @ [name]) originalGroup mineGroup theirGroup
                if List.isEmpty nested then
                    (Map.add name (Group mergedGroup) merged, conflicts)
                else
                    (merged, conflicts @ nested)
            | _ ->
                // Everything else is a conflict.
                (merged, conflicts @ [{ Path = path @ [name]; Mine = m; Theirs = t }])

    List.fold step (Map.empty<string, Node>, []) names

/// Joins two independently changed versions of a settings map with the help of the original.
let merge
    (original: Map<string, Node>)
    (mine: Map<string, Node>)
    (theirs: Map<string, Node>)
    : Result<Map<string, Node>, Conflict list> =

    let merged, conflicts = mergeMaps [] original mine theirs
    if List.isEmpty conflicts then
        Ok merged
    else
        Error (List.sortWith (fun a b -> comparePaths a.Path b.Path) conflicts)
