module Solution

open Given

/// Merges a single group of nodes against the original group.
/// Returns the merged group together with every conflict found inside it.
/// The conflicts come out in the order in which the names are visited, so a
/// nested group's conflicts stand exactly where that group stands.
let rec private mergeGroup
    (path: string list)
    (original: Map<string, Node>)
    (mine: Map<string, Node>)
    (theirs: Map<string, Node>)
    : Map<string, Node> * Conflict list =

    let names =
        seq {
            yield! Map.toSeq original |> Seq.map fst
            yield! Map.toSeq mine |> Seq.map fst
            yield! Map.toSeq theirs |> Seq.map fst
        }
        |> Seq.distinct
        |> Seq.sort

    let entries = ResizeArray<string * Node> ()
    let conflicts = ResizeArray<Conflict> ()

    for name in names do
        let m = Map.tryFind name mine
        let t = Map.tryFind name theirs
        let o = Map.tryFind name original

        if m = t then
            // Both sides agree, including the case where both removed it.
            match m with
            | Some node -> entries.Add (name, node)
            | None -> ()
        elif m = o then
            // Only they changed it, their version counts, removal included.
            match t with
            | Some node -> entries.Add (name, node)
            | None -> ()
        elif t = o then
            // Only I changed it, my version counts, removal included.
            match m with
            | Some node -> entries.Add (name, node)
            | None -> ()
        else
            match m, t with
            | Some (Group mineGroup), Some (Group theirGroup) ->
                // Both changed it and both are groups: merge them the same way.
                // A missing or non-group original counts as an empty group.
                let originalGroup =
                    match o with
                    | Some (Group group) -> group
                    | _ -> Map.empty<string, Node>

                let merged, inner =
                    mergeGroup (path @ [name]) originalGroup mineGroup theirGroup

                entries.Add (name, Group merged)

                for conflict in inner do
                    conflicts.Add conflict
            | _ ->
                conflicts.Add {
                    Path = path @ [name]
                    Mine = m
                    Theirs = t
                }

    Map.ofSeq entries, Seq.toList conflicts

/// Joins two independently changed versions of the same settings, using the
/// original as their common ancestor. Every name that both sides changed in
/// different ways, without a group on both sides, is reported as a conflict.
let merge
    (original: Map<string, Node>)
    (mine: Map<string, Node>)
    (theirs: Map<string, Node>)
    : Result<Map<string, Node>, Conflict list> =

    let merged, conflicts = mergeGroup [] original mine theirs

    if List.isEmpty conflicts then
        Ok merged
    else
        Error conflicts
