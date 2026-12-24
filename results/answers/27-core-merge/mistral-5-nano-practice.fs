module Solution

open Given

let merge (original: Map<string, Node>) (mine: Map<string, Node>) (theirs: Map<string, Node>) =
    let rec mergeMap path original mine theirs =
        let names =
            seq {
                yield! original |> Map.keys
                yield! mine |> Map.keys
                yield! theirs |> Map.keys
            }
            |> Seq.distinct
            |> List.ofSeq
            |> List.sortWith (fun left right ->
                System.StringComparer.Ordinal.Compare(left, right))

        let folder (entries, reversedConflicts) name =
            let entryPath = path @ [name]
            let originalNode = Map.tryFind name original
            let myNode = Map.tryFind name mine
            let theirNode = Map.tryFind name theirs

            match mergeEntry entryPath originalNode myNode theirNode with
            | Ok None ->
                entries, reversedConflicts
            | Ok (Some node) ->
                Map.add name node entries, reversedConflicts
            | Error conflicts ->
                entries, List.rev conflicts @ reversedConflicts

        let entries, reversedConflicts =
            names |> List.fold folder (Map.empty, [])

        let conflicts = List.rev reversedConflicts
        if List.isEmpty conflicts then
            Ok entries
        else
            Error conflicts

    and mergeEntry path original mine theirs =
        if mine = theirs then
            Ok mine
        elif mine = original then
            Ok theirs
        elif theirs = original then
            Ok mine
        else
            match mine, theirs with
            | Some (Group myGroup), Some (Group theirGroup) ->
                let originalGroup =
                    match original with
                    | Some (Group group) -> group
                    | _ -> Map.empty

                match mergeMap path originalGroup myGroup theirGroup with
                | Ok merged -> Ok (Some (Group merged))
                | Error conflicts -> Error conflicts
            | _ ->
                Error [
                    {
                        Path = path
                        Mine = mine
                        Theirs = theirs
                    }
                ]

    mergeMap [] original mine theirs
