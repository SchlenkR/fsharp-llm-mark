module Solution

open System
open Given

let merge
    (original: Map<string, Node>)
    (mine: Map<string, Node>)
    (theirs: Map<string, Node>)
    : Result<Map<string, Node>, Conflict list> =

    let conflicts = ResizeArray<Conflict>()

    let keysOf (o: Map<string, Node>) (m: Map<string, Node>) (t: Map<string, Node>) =
        seq {
            yield! o.Keys
            yield! m.Keys
            yield! t.Keys
        }
        |> Seq.distinct
        |> Seq.sortWith (fun a b -> String.CompareOrdinal(a, b))
        |> Seq.toList

    let rec mergeGroups
        (revPath: string list)
        (o: Map<string, Node>)
        (m: Map<string, Node>)
        (t: Map<string, Node>)
        : Result<Map<string, Node>, unit> =

        let initialConflicts = conflicts.Count
        let mutable result = Map.empty

        for name in keysOf o m t do
            let oNode = Map.tryFind name o
            let mNode = Map.tryFind name m
            let tNode = Map.tryFind name t

            if mNode = tNode then
                match mNode with
                | Some node -> result <- Map.add name node result
                | None -> ()
            elif mNode = oNode then
                match tNode with
                | Some node -> result <- Map.add name node result
                | None -> ()
            elif tNode = oNode then
                match mNode with
                | Some node -> result <- Map.add name node result
                | None -> ()
            else
                match mNode, tNode with
                | Some (Group mg), Some (Group tg) ->
                    let og =
                        match oNode with
                        | Some (Group og) -> og
                        | _ -> Map.empty

                    match mergeGroups (name :: revPath) og mg tg with
                    | Ok mergedGroup -> result <- Map.add name (Group mergedGroup) result
                    | Error () -> ()
                | _ ->
                    conflicts.Add {
                        Path = List.rev (name :: revPath)
                        Mine = mNode
                        Theirs = tNode
                    }

        if conflicts.Count = initialConflicts then Ok result else Error ()

    match mergeGroups [] original mine theirs with
    | Ok result -> Ok result
    | Error () -> Error (List.ofSeq conflicts)
