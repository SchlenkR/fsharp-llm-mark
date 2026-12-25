module Solution

open Given

let merge
    (original: Map<string, Node>)
    (mine: Map<string, Node>)
    (theirs: Map<string, Node>)
    : Result<Map<string, Node>, Conflict list> =

    // Merges one group level. Returns the merged group together with every
    // conflict found underneath, ordered by walking the names ordinally and
    // descending into merged groups where they stand.
    let rec mergeLevel
        (path: string list)
        (o: Map<string, Node>)
        (m: Map<string, Node>)
        (t: Map<string, Node>)
        : Map<string, Node> * Conflict list =

        let names =
            (Map.toList o @ Map.toList m @ Map.toList t)
            |> List.map fst
            |> Set.ofList
            |> Set.toList

        let step (acc, conflicts) name : Map<string, Node> * Conflict list =
            let onode = Map.tryFind name o
            let mnode = Map.tryFind name m
            let tnode = Map.tryFind name t

            let keep node =
                match node with
                | Some n -> Map.add name n acc
                | None -> acc

            if mnode = tnode then
                // Both sides agree, removals included.
                keep mnode, conflicts
            elif mnode = onode then
                // Only their side differs from the original.
                keep tnode, conflicts
            elif tnode = onode then
                // Only my side differs from the original.
                keep mnode, conflicts
            else
                match mnode, tnode with
                | Some (Group gm), Some (Group gt) ->
                    // Both sides changed the group; merge them. An original
                    // without a group here counts as an empty group.
                    let og =
                        match onode with
                        | Some (Group g) -> g
                        | _ -> Map.empty

                    let merged, inner = mergeLevel (path @ [ name ]) og gm gt
                    Map.add name (Group merged) acc, conflicts @ inner
                | _ ->
                    let conflict = { Path = path @ [ name ]; Mine = mnode; Theirs = tnode }
                    acc, conflicts @ [ conflict ]

        ((Map.empty, []), names)
        ||> List.fold step

    let merged, conflicts = mergeLevel [] original mine theirs

    if List.isEmpty conflicts then Ok merged else Error conflicts
