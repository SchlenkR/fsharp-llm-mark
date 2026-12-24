module Solution

open Given

let rec private mergeMaps
    (path: string list)
    (original: Map<string, Node>)
    (mine: Map<string, Node>)
    (theirs: Map<string, Node>)
    : Result<Map<string, Node>, Conflict list> =

    let keys =
        Seq.concat [
            original |> Map.toSeq |> Seq.map fst
            mine |> Map.toSeq |> Seq.map fst
            theirs |> Map.toSeq |> Seq.map fst
        ]
        |> Seq.distinct
        |> Seq.sortWith (fun a b -> System.StringComparer.Ordinal.Compare(a, b))
        |> Seq.toList

    let mergeEntry name =
        let o = Map.tryFind name original
        let m = Map.tryFind name mine
        let t = Map.tryFind name theirs

        if m = t then
            Ok m
        elif m = o then
            Ok t
        elif t = o then
            Ok m
        else
            match m, t with
            | Some (Group mg), Some (Group tg) ->
                let og =
                    match o with
                    | Some (Group g) -> g
                    | _ -> Map.empty

                mergeMaps (path @ [ name ]) og mg tg
                |> Result.map (fun merged -> Some (Group merged))
            | _ ->
                Error [
                    {
                        Path = path @ [ name ]
                        Mine = m
                        Theirs = t
                    }
                ]

    let rec loop remaining accMap accConflicts =
        match remaining with
        | [] ->
            if List.isEmpty accConflicts then
                Ok accMap
            else
                Error accConflicts
        | name :: rest ->
            match mergeEntry name with
            | Ok None ->
                loop rest accMap accConflicts
            | Ok (Some node) ->
                loop rest (Map.add name node accMap) accConflicts
            | Error conflicts ->
                loop rest accMap (accConflicts @ conflicts)

    loop keys Map.empty []

let merge
    (original: Map<string, Node>)
    (mine: Map<string, Node>)
    (theirs: Map<string, Node>)
    : Result<Map<string, Node>, Conflict list> =
    mergeMaps [] original mine theirs
