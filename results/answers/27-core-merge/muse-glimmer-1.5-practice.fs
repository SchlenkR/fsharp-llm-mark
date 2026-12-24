module Solution

open Given
open System

let rec mergeMaps (path: string list) (orig: Map<string, Node>) (mine: Map<string, Node>) (theirs: Map<string, Node>) : (Map<string, Node> * Conflict list) =
    let keys =
        (orig |> Map.toSeq |> Seq.map fst |> Seq.toList)
        @ (mine |> Map.toSeq |> Seq.map fst |> Seq.toList)
        @ (theirs |> Map.toSeq |> Seq.map fst |> Seq.toList)
        |> List.distinct
        |> List.sortWith (fun a b -> String.CompareOrdinal(a, b))
    let rec loop ks accMap accConf =
        match ks with
        | [] -> (accMap, List.rev accConf)
        | k :: rest ->
            let o = Map.tryFind k orig
            let m = Map.tryFind k mine
            let t = Map.tryFind k theirs
            let newMap, newConf =
                if m = t then
                    match m with
                    | Some v -> (Map.add k v accMap, accConf)
                    | None -> (accMap, accConf)
                elif m = o then
                    match t with
                    | Some v -> (Map.add k v accMap, accConf)
                    | None -> (accMap, accConf)
                elif t = o then
                    match m with
                    | Some v -> (Map.add k v accMap, accConf)
                    | None -> (accMap, accConf)
                else
                    match m, t with
                    | Some (Group mg), Some (Group tg) ->
                        let og =
                            match o with
                            | Some (Group og) -> og
                            | _ -> Map.empty
                        let subMap, subConf = mergeMaps (path @ [k]) og mg tg
                        // If subConf non-empty, we still need to keep? Overall will be Error, so map irrelevant.
                        // But preserve ordering: conflicts appended in order; we accumulate reversed, so push subConf reversed.
                        let conf' = List.foldBack (fun c acc -> c :: acc) subConf accConf
                        // Actually accConf is reversed list; we want final rev to be in order.
                        // Simpler: maintain accConf as reversed, so prepend subConf reversed.
                        // List.foldBack above builds subConf @ accConf, not correct.
                        // Recompute: new reversed = List.rev subConf @ accConf
                        let conf'' = List.rev subConf @ accConf
                        ignore conf'
                        (Map.add k (Group subMap) accMap, conf'')
                    | _ ->
                        let c = { Path = path @ [k]; Mine = m; Theirs = t }
                        (accMap, c :: accConf)
            loop rest newMap newConf
    loop keys Map.empty []

let merge (original: Map<string, Node>) (mine: Map<string, Node>) (theirs: Map<string, Node>) : Result<Map<string, Node>, Conflict list> =
    let merged, conflicts = mergeMaps [] original mine theirs
    if List.isEmpty conflicts then Ok merged else Error conflicts
