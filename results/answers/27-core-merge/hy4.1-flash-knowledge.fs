module Solution

open Given

let merge (original: Map<string, Node>) (mine: Map<string, Node>) (theirs: Map<string, Node>) : Result<Map<string, Node>, Conflict list> =
    let sortedKeys (maps: Map<string, Node> list) : string list =
        maps
        |> List.collect (fun m -> m |> Map.toSeq |> Seq.map fst |> Seq.toList)
        |> List.distinct
        |> List.sortWith (fun a b -> System.String.CompareOrdinal(a, b))

    let addOption (entries: Map<string, Node>) (key: string) (value: Node option) : Map<string, Node> =
        match value with
        | Some node -> Map.add key node entries
        | None -> entries

    let rec mergeGroup
        (revPath: string list)
        (orig: Map<string, Node>)
        (mineGroupMap: Map<string, Node>)
        (theirGroupMap: Map<string, Node>)
        : Map<string, Node> * Conflict list =

        let mutable result = Map.empty<string, Node>
        let conflicts = ResizeArray<Conflict>()

        for key in sortedKeys [ orig; mineGroupMap; theirGroupMap ] do
            let o = Map.tryFind key orig
            let m = Map.tryFind key mineGroupMap
            let t = Map.tryFind key theirGroupMap

            if m = t then
                result <- addOption result key m
            elif m = o then
                result <- addOption result key t
            elif t = o then
                result <- addOption result key m
            else
                match m, t with
                | Some (Group mineChild), Some (Group theirChild) ->
                    let origChild =
                        match o with
                        | Some (Group group) -> group
                        | _ -> Map.empty<string, Node>

                    let childResult, childConflicts =
                        mergeGroup (key :: revPath) origChild mineChild theirChild

                    result <- Map.add key (Group childResult) result

                    for conflict in childConflicts do
                        conflicts.Add(conflict)

                | _ ->
                    let conflict =
                        { Path = List.rev (key :: revPath)
                          Mine = m
                          Theirs = t }

                    conflicts.Add(conflict)

        result, List.ofSeq conflicts

    let result, conflicts = mergeGroup [] original mine theirs
    if List.isEmpty conflicts then Ok result else Error conflicts
