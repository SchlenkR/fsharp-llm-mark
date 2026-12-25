module Solution

open Given

// Merges two versions of one group against the original entries of that group.
// The first argument is the path of the group itself, used as the prefix of the
// paths of its entries. Returns the merged entries together with every conflict
// found below the group, in the order in which the entries stand.
let rec mergeGroup (path: string list) (original: Map<string, Node>) (mine: Map<string, Node>) (theirs: Map<string, Node>) : Map<string, Node> * Conflict list =
    // Every name that either side knows about. A name that only the original
    // knows about counts as removed on both sides, so it needs no entry here.
    let names =
        Set.ofList (List.map fst (Map.toList mine) @ List.map fst (Map.toList theirs))
        |> Set.toList

    let entries =
        List.map
            (fun name ->
                let entryPath = path @ [ name ]

                (name,
                 resolveEntry entryPath (Map.tryFind name original) (Map.tryFind name mine) (Map.tryFind name theirs)))
            names

    let conflicts = List.collect (fun (_, (_, conflicts)) -> conflicts) entries

    let merged =
        entries
        // A removed entry (None) does not stand in the merged map at all.
        |> List.choose (fun (name, (node, _)) -> Option.map (fun node -> (name, node)) node)
        |> Map.ofList

    merged, conflicts

// Joins one entry of my version and their version with the help of the
// original entry. Returns the winning node, or None when the entry is removed,
// together with the conflicts raised while resolving it.
and resolveEntry (path: string list) (original: Node option) (mine: Node option) (theirs: Node option) : Node option * Conflict list =
    if mine = theirs then
        // Both sides agree, that is the result; both having removed it included.
        mine, []
    elif mine = original then
        // Only their side differs, so their version counts, removals included.
        theirs, []
    elif theirs = original then
        // Only my side differs, so my version counts, removals included.
        mine, []
    else
        match mine, theirs with
        | Some (Group mineGroup), Some (Group theirGroup) ->
            // Both sides changed and both hold a group: the groups are merged
            // by the same rules. An original that has no group there counts as
            // an empty group.
            let originalGroup =
                match original with
                | Some (Group group) -> group
                | _ -> Map.empty

            let mergedGroup, conflicts = mergeGroup path originalGroup mineGroup theirGroup
            Some (Group mergedGroup), conflicts
        | _ ->
            // Anything else is a conflict.
            None, [ { Path = path; Mine = mine; Theirs = theirs } ]

// Joins my version and their version of the settings with the help of the
// original. Returns the merged settings, or the list of all conflicts.
let merge (original: Map<string, Node>) (mine: Map<string, Node>) (theirs: Map<string, Node>) : Result<Map<string, Node>, Conflict list> =
    let merged, conflicts = mergeGroup [] original mine theirs

    if List.isEmpty conflicts then
        Ok merged
    else
        Error conflicts
