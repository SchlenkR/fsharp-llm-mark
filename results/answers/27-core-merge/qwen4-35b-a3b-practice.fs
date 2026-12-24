module Solution

open Given

/// Merges two independently changed settings maps against their common original.
let merge (original: Map<string, Node>) (mine: Map<string, Node>) (theirs: Map<string, Node>) : Result<Map<string, Node>, Conflict list> =
    let rec go (path: string list) (orig: Map<string, Node>) (m: Map<string, Node>) (t: Map<string, Node>) =
        let keys =
            seq {
                yield! Map.toSeq orig
                yield! Map.toSeq m
                yield! Map.toSeq t
            }
            |> Seq.map fst
            |> Seq.distinct
            |> Seq.toList
            |> List.sort

        let addEntry acc key nodeOpt =
            match nodeOpt with
            | Some n -> (Map.add key n (fst acc), snd acc)
            | None -> acc

        List.fold
            (fun acc key ->
                let o = Map.tryFind key orig
                let mv = Map.tryFind key m
                let tv = Map.tryFind key t
                if mv = tv then
                    // Both sides agree, including both having removed the entry.
                    addEntry acc key mv
                elif mv = o then
                    // Only their side differs from the original.
                    addEntry acc key tv
                elif tv = o then
                    // Only my side differs from the original.
                    addEntry acc key mv
                else
                    match mv, tv with
                    | Some (Group gm), Some (Group gt) ->
                        // Both sides changed differently; merge the groups recursively.
                        // A non-group (or missing) original counts as an empty group.
                        let og =
                            match o with
                            | Some (Group g) -> g
                            | _ -> Map.empty
                        match go (path @ [ key ]) og gm gt with
                        | (merged, cs) ->
                            if List.isEmpty cs then
                                (Map.add key (Group merged) (fst acc), snd acc)
                            else
                                (fst acc, snd acc @ cs)
                    | _ ->
                        (fst acc, snd acc @ [ { Path = path @ [ key ]; Mine = mv; Theirs = tv } ])
            )
            (Map.empty, [])
            keys

    let result, conflicts = go [] original mine theirs
    if List.isEmpty conflicts then Ok result else Error conflicts
