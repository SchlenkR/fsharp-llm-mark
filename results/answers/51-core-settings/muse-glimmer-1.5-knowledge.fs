module Solution

open Given

let rec mergeMaps
    (path: string list)
    (original: Map<string, Node>)
    (mine: Map<string, Node>)
    (theirs: Map<string, Node>) : Result<Map<string, Node>, Conflict list> =
    let keys =
        (Map.keys original |> Seq.toList)
        @ (Map.keys mine |> Seq.toList)
        @ (Map.keys theirs |> Seq.toList)
        |> List.distinct
        |> List.sortWith (fun a b -> String.CompareOrdinal(a, b))

    let (entries, conflicts) =
        keys
        |> List.fold
            (fun (entries, conflicts) key ->
                let originalNode = Map.tryFind key original
                let mineNode = Map.tryFind key mine
                let theirsNode = Map.tryFind key theirs

                if mineNode = theirsNode then
                    match mineNode with
                    | Some node -> ((key, node) :: entries, conflicts)
                    | None -> (entries, conflicts)
                elif mineNode = originalNode then
                    match theirsNode with
                    | Some node -> ((key, node) :: entries, conflicts)
                    | None -> (entries, conflicts)
                elif theirsNode = originalNode then
                    match mineNode with
                    | Some node -> ((key, node) :: entries, conflicts)
                    | None -> (entries, conflicts)
                else
                    match mineNode, theirsNode with
                    | Some (Group mineGroup), Some (Group theirsGroup) ->
                        let originalGroup: Map<string, Node> =
                            match originalNode with
                            | Some (Group group) -> group
                            | _ -> Map.empty

                        match mergeMaps (path @ [ key ]) originalGroup mineGroup theirsGroup with
                        | Ok mergedGroup -> ((key, Group mergedGroup) :: entries, conflicts)
                        | Error subConflicts -> (entries, conflicts @ subConflicts)
                    | _ ->
                        let conflict =
                            { Path = path @ [ key ]
                              Mine = mineNode
                              Theirs = theirsNode }

                        (entries, conflicts @ [ conflict ]))
            ([], [])

    if List.isEmpty conflicts then
        Ok (Map.ofList (List.rev entries))
    else
        Error conflicts

let merge
    (original: Map<string, Node>)
    (mine: Map<string, Node>)
    (theirs: Map<string, Node>) : Result<Map<string, Node>, Conflict list> =
    mergeMaps [] original mine theirs
