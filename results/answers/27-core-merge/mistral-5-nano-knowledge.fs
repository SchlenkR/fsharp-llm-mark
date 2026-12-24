module Solution

open Given

let merge
    (original: Map<string, Node>)
    (mine: Map<string, Node>)
    (theirs: Map<string, Node>)
    : Result<Map<string, Node>, Conflict list> =

    let rec mergeGroup
        path
        (original: Map<string, Node>)
        (mine: Map<string, Node>)
        (theirs: Map<string, Node>)
        : Result<Map<string, Node>, Conflict list> =
        let names =
            [ original; mine; theirs ]
            |> List.collect (Map.toSeq >> Seq.map fst)
            |> Set.ofList

        let mutable merged: Map<string, Node> = Map.empty
        let mutable conflicts: Conflict list = []

        for name in names do
            let originalNode = Map.tryFind name original
            let mineNode = Map.tryFind name mine
            let theirsNode = Map.tryFind name theirs
            let fullPath = path @ [ name ]

            let outcome: Result<Node option, Conflict list> =
                if mineNode = theirsNode then
                    Ok mineNode
                elif mineNode = originalNode then
                    Ok theirsNode
                elif theirsNode = originalNode then
                    Ok mineNode
                else
                    match mineNode, theirsNode with
                    | Some (Group mineChildren), Some (Group theirsChildren) ->
                        let originalChildren =
                            match originalNode with
                            | Some (Group children) -> children
                            | _ -> Map.empty

                        match mergeGroup fullPath originalChildren mineChildren theirsChildren with
                        | Ok children -> Ok (Some (Group children))
                        | Error nestedConflicts -> Error nestedConflicts
                    | _ ->
                        Error [
                            {
                                Path = fullPath
                                Mine = mineNode
                                Theirs = theirsNode
                            }
                        ]

            match outcome with
            | Ok (Some node) -> merged <- Map.add name node merged
            | Ok None -> ()
            | Error nestedConflicts ->
                conflicts <- List.revAppend nestedConflicts conflicts

        if List.isEmpty conflicts then
            Ok merged
        else
            Error (List.rev conflicts)

    mergeGroup [] original mine theirs
