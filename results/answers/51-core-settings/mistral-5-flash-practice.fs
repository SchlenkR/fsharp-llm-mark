module Solution

open System
open System.Collections.Generic
open Given

let merge
    (original: Map<string, Node>)
    (mine: Map<string, Node>)
    (theirs: Map<string, Node>)
    : Result<Map<string, Node>, Conflict list> =
    let conflicts = ResizeArray<Conflict>()

    let rec mergeGroups
        path
        (originalGroup: Map<string, Node>)
        (myGroup: Map<string, Node>)
        (theirGroup: Map<string, Node>) =
        let names = HashSet<string>(StringComparer.Ordinal)

        for name in Map.keys originalGroup do
            names.Add name |> ignore
        for name in Map.keys myGroup do
            names.Add name |> ignore
        for name in Map.keys theirGroup do
            names.Add name |> ignore

        let sortedNames =
            names
            |> Seq.toList
            |> List.sortWith (fun left right -> StringComparer.Ordinal.Compare(left, right))

        let mutable mergedGroup = Map.empty

        for name in sortedNames do
            let originalNode = Map.tryFind name originalGroup
            let myNode = Map.tryFind name myGroup
            let theirNode = Map.tryFind name theirGroup
            let entryPath = path @ [ name ]

            if myNode = theirNode then
                match myNode with
                | Some node -> mergedGroup <- Map.add name node mergedGroup
                | None -> ()
            elif myNode = originalNode then
                match theirNode with
                | Some node -> mergedGroup <- Map.add name node mergedGroup
                | None -> ()
            elif theirNode = originalNode then
                match myNode with
                | Some node -> mergedGroup <- Map.add name node mergedGroup
                | None -> ()
            else
                match myNode, theirNode with
                | Some (Group myChildren), Some (Group theirChildren) ->
                    let originalChildren =
                        match originalNode with
                        | Some (Group children) -> children
                        | _ -> Map.empty

                    let mergedChildren =
                        mergeGroups entryPath originalChildren myChildren theirChildren

                    mergedGroup <- Map.add name (Group mergedChildren) mergedGroup
                | _ ->
                    conflicts.Add {
                        Path = entryPath
                        Mine = myNode
                        Theirs = theirNode
                    }

        mergedGroup

    let merged = mergeGroups [] original mine theirs

    if conflicts.Count = 0 then
        Ok merged
    else
        Error (Seq.toList conflicts)
