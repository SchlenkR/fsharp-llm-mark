module Solution

open Given

let private mergeMaps (original: Map<string, Node>) (mine: Map<string, Node>) (theirs: Map<string, Node>) : Result<Map<string, Node>, Conflict list> =
    let keys =
        (Map.toSeq original |> Seq.map fst)
        |> Seq.append (Map.toSeq mine |> Seq.map fst)
        |> Seq.append (Map.toSeq theirs |> Seq.map fst)
        |> Seq.distinct
        |> Seq.sortWith (fun a b -> System.String.CompareOrdinal(a, b))
        |> List.ofSeq

    let rec process (ks: string list) (accMap: Map<string, Node>) (accConflicts: Conflict list) : Result<Map<string, Node>, Conflict list> =
        match ks with
        | [] ->
            if List.isEmpty accConflicts then Ok accMap
            else Error accConflicts
        | key :: rest ->
            let o = Map.tryFind key original
            let m = Map.tryFind key mine
            let t = Map.tryFind key theirs

            if m = t then
                match m with
                | Some node -> process rest (Map.add key node accMap) accConflicts
                | None -> process rest accMap accConflicts
            elif m = o then
                match t with
                | Some node -> process rest (Map.add key node accMap) accConflicts
                | None -> process rest accMap accConflicts
            elif t = o then
                match m with
                | Some node -> process rest (Map.add key node accMap) accConflicts
                | None -> process rest accMap accConflicts
            else
                match m, t with
                | Some (Group mineGroup), Some (Group theirsGroup) ->
                    let origGroup =
                        match o with
                        | Some (Group g) -> g
                        | _ -> Map.empty
                    match mergeMaps origGroup mineGroup theirsGroup with
                    | Ok mergedGroup ->
                        process rest (Map.add key (Group mergedGroup) accMap) accConflicts
                    | Error conflicts ->
                        let prefixed =
                            conflicts |> List.map (fun c -> { c with Path = key :: c.Path })
                        process rest accMap (accConflicts @ prefixed)
                | _ ->
                    let conflict = { Path = [key]; Mine = m; Theirs = t }
                    process rest accMap (accConflicts @ [conflict])

    process keys Map.empty []

let merge (original: Map<string, Node>) (mine: Map<string, Node>) (theirs: Map<string, Node>) : Result<Map<string, Node>, Conflict list> =
    mergeMaps original mine theirs
