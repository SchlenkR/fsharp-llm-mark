module Solution

open System
open Given

let merge (original: Map<string, Node>) (mine: Map<string, Node>) (theirs: Map<string, Node>) : Result<Map<string, Node>, Conflict list> =
    let rec mergeMaps (path: string list) (original: Map<string, Node>) (mine: Map<string, Node>) (theirs: Map<string, Node>) : Map<string, Node> * Conflict list =
        let names =
            seq {
                for entry in original do
                    yield entry.Key

                for entry in mine do
                    yield entry.Key

                for entry in theirs do
                    yield entry.Key
            }
            |> Seq.distinct
            |> Seq.sortWith (fun left right -> StringComparer.Ordinal.Compare(left, right))
            |> Seq.toList

        let mutable merged = Map.empty<string, Node>
        let conflicts = System.Collections.Generic.List<Conflict>()

        for name in names do
            let before = Map.tryFind name original
            let myNode = Map.tryFind name mine
            let theirNode = Map.tryFind name theirs
            let mutable selected: Node option = None

            if myNode = theirNode then
                selected <- myNode
            elif myNode = before then
                selected <- theirNode
            elif theirNode = before then
                selected <- myNode
            else
                match myNode, theirNode with
                | Some (Group myGroup), Some (Group theirGroup) ->
                    let originalGroup =
                        match before with
                        | Some (Group nodes) -> nodes
                        | _ -> Map.empty

                    let childMerged, childConflicts =
                        mergeMaps (path @ [ name ]) originalGroup myGroup theirGroup

                    selected <- Some (Group childMerged)
                    conflicts.AddRange(childConflicts)
                | _ ->
                    let conflict: Conflict =
                        { Path = path @ [ name ]
                          Mine = myNode
                          Theirs = theirNode }

                    conflicts.Add(conflict)

            match selected with
            | Some node -> merged <- Map.add name node merged
            | None -> ()

        merged, List.ofSeq conflicts

    let merged, conflicts = mergeMaps [] original mine theirs

    match conflicts with
    | [] -> Ok merged
    | _ -> Error conflicts
