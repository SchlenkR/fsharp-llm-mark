module Solution

open System
open Given

let merge
    (original: Map<string, Node>)
    (mine: Map<string, Node>)
    (theirs: Map<string, Node>)
    : Result<Map<string, Node>, Conflict list> =

    let sortedKeys (maps: Map<string, Node> list) : string list =
        maps
        |> List.collect (fun m -> m |> Map.toSeq |> Seq.map fst |> Seq.toList)
        |> Seq.distinct
        |> Seq.sortWith (fun a b -> String.CompareOrdinal(a, b))
        |> Seq.toList

    let addIfPresent name node acc =
        match node with
        | Some n -> Map.add name n acc
        | None -> acc

    let rec mergeMap
        (revPath: string list)
        (orig: Map<string, Node>)
        (my: Map<string, Node>)
        (their: Map<string, Node>)
        : Result<Map<string, Node>, Conflict list> =

        let initial: Map<string, Node> * Conflict list = (Map.empty, [])

        let (merged, revConflicts) =
            sortedKeys [ orig; my; their ]
            |> List.fold (fun (accMap, accConflicts) name ->
                let o = Map.tryFind name orig
                let m = Map.tryFind name my
                let t = Map.tryFind name their

                match m, t with
                | _ when m = t -> (addIfPresent name m accMap, accConflicts)
                | _ when m = o -> (addIfPresent name t accMap, accConflicts)
                | _ when t = o -> (addIfPresent name m accMap, accConflicts)

                | Some (Group myGroup), Some (Group theirGroup) ->
                    let origGroup =
                        match o with
                        | Some (Group g) -> g
                        | _ -> Map.empty

                    match mergeMap (name :: revPath) origGroup myGroup theirGroup with
                    | Ok groupMap -> (Map.add name (Group groupMap) accMap, accConflicts)
                    | Error groupConflicts ->
                        (accMap, (List.rev groupConflicts) @ accConflicts)

                | _ ->
                    let conflict =
                        { Path = List.rev (name :: revPath)
                          Mine = m
                          Theirs = t }
                    (accMap, conflict :: accConflicts))
                initial

        if List.isEmpty revConflicts then
            Ok merged
        else
            Error (List.rev revConflicts)

    mergeMap [] original mine theirs
