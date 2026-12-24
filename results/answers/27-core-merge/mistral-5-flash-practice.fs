module Solution

open Given

let merge (original: Map<string, Node>) (mine: Map<string, Node>) (theirs: Map<string, Node>) : Result<Map<string, Node>, Conflict list> =
    let rec mergeMaps (revPath: string list) (original: Map<string, Node>) (mine: Map<string, Node>) (theirs: Map<string, Node>) =
        let names =
            Seq.append (Seq.append (Map.keys original) (Map.keys mine)) (Map.keys theirs)
            |> Seq.distinct
            |> Seq.sortWith (fun a b -> System.StringComparer.Ordinal.Compare(a, b))
            |> List.ofSeq

        let mergeEntry name =
            let originalNode = Map.tryFind name original
            let myNode = Map.tryFind name mine
            let theirNode = Map.tryFind name theirs

            if myNode = theirNode then
                myNode, []
            elif myNode = originalNode then
                theirNode, []
            elif theirNode = originalNode then
                myNode, []
            else
                match myNode, theirNode with
                | Some (Group myGroup), Some (Group theirGroup) ->
                    let originalGroup =
                        match originalNode with
                        | Some (Group group) -> group
                        | _ -> Map.empty

                    let mergedGroup, conflicts =
                        mergeMaps (name :: revPath) originalGroup myGroup theirGroup

                    Some (Group mergedGroup), conflicts
                | _ ->
                    None,
                    [ { Path = List.rev (name :: revPath)
                        Mine = myNode
                        Theirs = theirNode } ]

        let results = names |> List.map (fun name -> name, mergeEntry name)

        let merged =
            results
            |> List.fold (fun acc (name, (node, _)) ->
                match node with
                | Some node -> Map.add name node acc
                | None -> acc) Map.empty

        let conflicts = results |> List.collect (fun (_, (_, conflicts)) -> conflicts)
        merged, conflicts

    let merged, conflicts = mergeMaps [] original mine theirs
    if List.isEmpty conflicts then Ok merged else Error conflicts
