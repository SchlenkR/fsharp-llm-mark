module Solution

open Given

let merge
    (original: Map<string, Node>)
    (mine: Map<string, Node>)
    (theirs: Map<string, Node>)
    : Result<Map<string, Node>, Conflict list> =

    let rec nodeEqual (left: Node) (right: Node) =
        match left, right with
        | Value leftValue, Value rightValue -> leftValue = rightValue
        | Group leftGroup, Group rightGroup -> mapEqual leftGroup rightGroup
        | _ -> false

    and mapEqual (left: Map<string, Node>) (right: Map<string, Node>) =
        if Map.count left <> Map.count right then
            false
        else
            left
            |> Map.toList
            |> List.forall (fun (key, value) ->
                match Map.tryFind key right with
                | Some rightValue -> nodeEqual value rightValue
                | None -> false)

    let optionEqual (left: Node option) (right: Node option) =
        match left, right with
        | None, None -> true
        | Some leftNode, Some rightNode -> nodeEqual leftNode rightNode
        | _ -> false

    let rec mergeGroup
        (path: string list)
        (originalGroup: Map<string, Node>)
        (mineGroup: Map<string, Node>)
        (theirsGroup: Map<string, Node>)
        : Result<Map<string, Node>, Conflict list> =
        let keys =
            [ originalGroup; mineGroup; theirsGroup ]
            |> List.collect (fun map -> map |> Map.toList |> List.map fst)
            |> List.distinct
            |> List.sortWith (fun left right ->
                System.StringComparer.Ordinal.Compare(left, right))

        let merged, conflicts =
            keys
            |> List.fold (fun (merged, conflicts) key ->
                let originalNode = Map.tryFind key originalGroup
                let mineNode = Map.tryFind key mineGroup
                let theirsNode = Map.tryFind key theirsGroup
                let currentPath = path @ [ key ]

                let addNode (node: Node option) =
                    match node with
                    | Some value -> Map.add key value merged, conflicts
                    | None -> merged, conflicts

                let addConflict (left: Node option) (right: Node option) =
                    let conflict: Conflict =
                        { Path = currentPath
                          Mine = left
                          Theirs = right }
                    merged, conflicts @ [ conflict ]

                if optionEqual mineNode theirsNode then
                    addNode mineNode
                elif optionEqual mineNode originalNode then
                    addNode theirsNode
                elif optionEqual theirsNode originalNode then
                    addNode mineNode
                else
                    match mineNode, theirsNode with
                    | Some (Group mineChildren), Some (Group theirsChildren) ->
                        let originalChildren: Map<string, Node> =
                            match originalNode with
                            | Some (Group children) -> children
                            | _ -> Map.empty
                        match mergeGroup currentPath originalChildren mineChildren theirsChildren with
                        | Ok children -> addNode (Some (Group children))
                        | Error nestedConflicts ->
                            merged, conflicts @ nestedConflicts
                    | _ -> addConflict mineNode theirsNode) (Map.empty<string, Node>, [])

        if List.isEmpty conflicts then
            Ok merged
        else
            Error conflicts

    mergeGroup [] original mine theirs
