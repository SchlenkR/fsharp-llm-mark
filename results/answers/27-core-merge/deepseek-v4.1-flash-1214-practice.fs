module Solution

open Given

let private ordinalCompare (a: string) (b: string) =
    System.StringComparer.Ordinal.Compare(a, b)

let rec private mergeMaps
    (path: string list)
    (original: Map<string, Node>)
    (mine: Map<string, Node>)
    (theirs: Map<string, Node>)
    : Result<Map<string, Node>, Conflict list> =

    let keys =
        Seq.concat
            [ original |> Map.toSeq |> Seq.map fst
              mine |> Map.toSeq |> Seq.map fst
              theirs |> Map.toSeq |> Seq.map fst ]
        |> Seq.distinct
        |> Seq.sortWith ordinalCompare
        |> Seq.toList

    let results =
        keys
        |> List.map (fun key ->
            let o = Map.tryFind key original
            let m = Map.tryFind key mine
            let t = Map.tryFind key theirs

            let entryResult =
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

                        match mergeMaps (path @ [ key ]) og mg tg with
                        | Ok merged -> Ok (Some (Group merged))
                        | Error conflicts -> Error conflicts
                    | _ ->
                        Error
                            [ { Path = path @ [ key ]
                                Mine = m
                                Theirs = t } ]

            key, entryResult)

    let conflicts =
        results
        |> List.collect (fun (_, result) ->
            match result with
            | Error cs -> cs
            | Ok _ -> [])

    if not (List.isEmpty conflicts) then
        Error conflicts
    else
        let merged =
            results
            |> List.choose (fun (key, result) ->
                match result with
                | Ok (Some node) -> Some (key, node)
                | Ok None -> None
                | Error _ -> None)
            |> Map.ofList

        Ok merged

let merge
    (original: Map<string, Node>)
    (mine: Map<string, Node>)
    (theirs: Map<string, Node>)
    : Result<Map<string, Node>, Conflict list> =
    mergeMaps [] original mine theirs
