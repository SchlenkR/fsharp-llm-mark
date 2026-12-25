module Solution

open Given

let merge (original: Map<string, Node>) (mine: Map<string, Node>) (theirs: Map<string, Node>) : Result<Map<string, Node>, Conflict list> =
    let rec mergeMaps (reversedPath: string list) (originalMap: Map<string, Node>) (myMap: Map<string, Node>) (theirMap: Map<string, Node>) : Result<Map<string, Node>, Conflict list> =
        let keys =
            (Map.toList originalMap |> List.map fst)
            @ (Map.toList myMap |> List.map fst)
            @ (Map.toList theirMap |> List.map fst)
            |> List.distinct
            |> List.sortWith (fun a b -> System.StringComparer.Ordinal.Compare(a, b))

        let mutable resultMap = Map.empty<string, Node>
        let conflicts = System.Collections.Generic.List<Conflict>()

        for name in keys do
            let originalOption = Map.tryFind name originalMap
            let myOption = Map.tryFind name myMap
            let theirOption = Map.tryFind name theirMap

            if myOption = theirOption then
                match myOption with
                | Some node -> resultMap <- Map.add name node resultMap
                | None -> ()
            elif originalOption = myOption then
                match theirOption with
                | Some node -> resultMap <- Map.add name node resultMap
                | None -> ()
            elif originalOption = theirOption then
                match myOption with
                | Some node -> resultMap <- Map.add name node resultMap
                | None -> ()
            else
                match myOption, theirOption with
                | Some (Group myGroup), Some (Group theirGroup) ->
                    let originalGroupMap =
                        match originalOption with
                        | Some (Group originalGroup) -> originalGroup
                        | _ -> Map.empty<string, Node>

                    match mergeMaps (name :: reversedPath) originalGroupMap myGroup theirGroup with
                    | Ok mergedGroup ->
                        resultMap <- Map.add name (Group mergedGroup) resultMap
                    | Error groupConflicts ->
                        for conflict in groupConflicts do
                            conflicts.Add(conflict)
                | _ ->
                    conflicts.Add({ Path = List.rev (name :: reversedPath); Mine = myOption; Theirs = theirOption })

        if conflicts.Count = 0 then
            Ok resultMap
        else
            Error (List.ofSeq conflicts)

    mergeMaps [] original mine theirs
