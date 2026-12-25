module Solution

open Given

let rec mergeMaps
    (path: string list)
    (original: Map<string, Node>)
    (mine: Map<string, Node>)
    (theirs: Map<string, Node>)
    : Result<Map<string, Node>, Conflict list> =
    let mergeEntry
        (name: string)
        (originalNode: Node option)
        (mineNode: Node option)
        (theirsNode: Node option)
        : Result<Node option, Conflict list> =
        let entryPath = path @ [name]

        if mineNode = theirsNode then
            Ok mineNode
        elif mineNode = originalNode then
            Ok theirsNode
        elif theirsNode = originalNode then
            Ok mineNode
        else
            match mineNode, theirsNode with
            | Some (Group mineGroup), Some (Group theirsGroup) ->
                let originalGroup =
                    match originalNode with
                    | Some (Group group) -> group
                    | _ -> Map.empty

                match mergeMaps entryPath originalGroup mineGroup theirsGroup with
                | Ok mergedGroup -> Ok (Some (Group mergedGroup))
                | Error conflicts -> Error conflicts
            | _ ->
                Error [
                    {
                        Path = entryPath
                        Mine = mineNode
                        Theirs = theirsNode
                    }
                ]

    let names =
        [ Map.toList original; Map.toList mine; Map.toList theirs ]
        |> List.concat
        |> List.map fst
        |> List.distinct
        |> List.sortWith (fun left right -> System.String.CompareOrdinal(left, right))

    let folder (merged, conflictsReversed) name =
        let originalNode = Map.tryFind name original
        let mineNode = Map.tryFind name mine
        let theirsNode = Map.tryFind name theirs

        match mergeEntry name originalNode mineNode theirsNode with
        | Ok (Some node) -> Map.add name node merged, conflictsReversed
        | Ok None -> merged, conflictsReversed
        | Error conflicts ->
            let conflictsReversed =
                conflicts
                |> List.fold (fun accumulated conflict -> conflict :: accumulated) conflictsReversed
            merged, conflictsReversed

    let merged, conflictsReversed =
        names
        |> List.fold folder (Map.empty, [])

    let conflicts = List.rev conflictsReversed
    if List.isEmpty conflicts then Ok merged else Error conflicts

let merge
    (original: Map<string, Node>)
    (mine: Map<string, Node>)
    (theirs: Map<string, Node>)
    : Result<Map<string, Node>, Conflict list> =
    mergeMaps [] original mine theirs
