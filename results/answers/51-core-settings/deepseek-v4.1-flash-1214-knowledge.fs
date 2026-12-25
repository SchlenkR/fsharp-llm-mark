module Solution

open Given

let merge (original: Map<string, Node>) (mine: Map<string, Node>) (theirs: Map<string, Node>) : Result<Map<string, Node>, Conflict list> =
    let rec mergeGroup (path: string list) (orig: Map<string, Node>) (my: Map<string, Node>) (their: Map<string, Node>) : Result<Map<string, Node>, Conflict list> =
        let keys =
            [ yield! (orig |> Map.toSeq |> Seq.map fst)
              yield! (my |> Map.toSeq |> Seq.map fst)
              yield! (their |> Map.toSeq |> Seq.map fst) ]
            |> List.distinct
            |> List.sortWith (fun a b -> System.String.CompareOrdinal(a, b))

        let mutable merged : Map<string, Node> = Map.empty
        let mutable conflictsRev : Conflict list = []
        let mutable hasConflict = false

        for key in keys do
            let o = Map.tryFind key orig
            let m = Map.tryFind key my
            let t = Map.tryFind key their
            let currentPath = path @ [key]

            let outcome : Result<Node option, Conflict list> =
                if m = t then
                    Ok m
                elif m = o then
                    Ok t
                elif t = o then
                    Ok m
                else
                    match m, t with
                    | Some (Group mg), Some (Group tg) ->
                        let og : Map<string, Node> =
                            match o with
                            | Some (Group g) -> g
                            | _ -> Map.empty
                        match mergeGroup currentPath og mg tg with
                        | Ok mergedGroup -> Ok (Some (Group mergedGroup))
                        | Error cs -> Error cs
                    | _ ->
                        Error [ { Path = currentPath; Mine = m; Theirs = t } ]

            match outcome with
            | Ok None -> ()
            | Ok (Some node) -> merged <- Map.add key node merged
            | Error cs ->
                hasConflict <- true
                conflictsRev <- (List.rev cs) @ conflictsRev

        if hasConflict then
            Error (List.rev conflictsRev)
        else
            Ok merged

    mergeGroup [] original mine theirs
