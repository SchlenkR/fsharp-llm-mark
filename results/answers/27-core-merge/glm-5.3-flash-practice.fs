module Solution

open Given

let merge (original: Map<string, Node>) (mine: Map<string, Node>) (theirs: Map<string, Node>) : Result<Map<string, Node>, Conflict list> =
    let rec mergeMaps path (o: Map<string, Node>) (m: Map<string, Node>) (t: Map<string, Node>) =
        let keys =
            Seq.append (Seq.append (Map.toSeq o) (Map.toSeq m)) (Map.toSeq t)
            |> Seq.map fst
            |> Seq.distinct
            |> List.ofSeq
            |> List.sort
        let folder (accMap, accConflicts) name =
            let ov = Map.tryFind name o
            let mv = Map.tryFind name m
            let tv = Map.tryFind name t
            if mv = tv then
                (match mv with
                 | Some v -> Map.add name v accMap
                 | None -> accMap),
                accConflicts
            elif mv = ov then
                (match tv with
                 | Some v -> Map.add name v accMap
                 | None -> accMap),
                accConflicts
            elif tv = ov then
                (match mv with
                 | Some v -> Map.add name v accMap
                 | None -> accMap),
                accConflicts
            else
                match mv, tv with
                | Some (Group mg), Some (Group tg) ->
                    let og =
                        match ov with
                        | Some (Group og) -> og
                        | _ -> Map.empty
                    match mergeMaps (path @ [ name ]) og mg tg with
                    | Ok merged -> Map.add name (Group merged) accMap, accConflicts
                    | Error conflicts -> accMap, accConflicts @ conflicts
                | _ ->
                    accMap,
                    accConflicts @ [ { Path = path @ [ name ]; Mine = mv; Theirs = tv } ]
        let result = List.fold folder (Map.empty, []) keys
        if List.isEmpty (snd result) then Ok (fst result) else Error (snd result)

    mergeMaps [] original mine theirs
