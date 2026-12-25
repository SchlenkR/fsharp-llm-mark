module Solution

open Given

let merge
    (original: Map<string, Node>)
    (mine: Map<string, Node>)
    (theirs: Map<string, Node>)
    : Result<Map<string, Node>, Conflict list> =
    let rec mergeMaps
        (path: string list)
        (orig: Map<string, Node>)
        (mine: Map<string, Node>)
        (theirs: Map<string, Node>)
        : Map<string, Node> * Conflict list =
        let keys =
            Seq.concat [ Map.keys orig; Map.keys mine; Map.keys theirs ]
            |> Seq.distinct
            |> Seq.sortWith (fun a b -> System.String.CompareOrdinal(a, b))

        let result = ResizeArray<string * Node>()
        let conflicts = ResizeArray<Conflict>()

        for key in keys do
            let o = Map.tryFind key orig
            let m = Map.tryFind key mine
            let t = Map.tryFind key theirs
            let entryPath = path @ [ key ]

            if m = t then
                match m with
                | Some node -> result.Add(key, node)
                | None -> ()
            elif m = o then
                match t with
                | Some node -> result.Add(key, node)
                | None -> ()
            elif t = o then
                match m with
                | Some node -> result.Add(key, node)
                | None -> ()
            else
                match m, t with
                | Some (Group mg), Some (Group tg) ->
                    let og =
                        match o with
                        | Some (Group g) -> g
                        | _ -> Map.empty

                    let childMap, childConflicts = mergeMaps entryPath og mg tg

                    if List.isEmpty childConflicts then
                        result.Add(key, Group childMap)
                    else
                        conflicts.AddRange(childConflicts)
                | _ ->
                    conflicts.Add({ Path = entryPath; Mine = m; Theirs = t })

        Map.ofSeq result, List.ofSeq conflicts

    let merged, conflicts = mergeMaps [] original mine theirs

    if List.isEmpty conflicts then
        Ok merged
    else
        Error conflicts
