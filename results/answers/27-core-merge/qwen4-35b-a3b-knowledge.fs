module Solution

open Given

let rec private mergeGroup (path: string list) (original: Map<string, Node>) (mine: Map<string, Node>) (theirs: Map<string, Node>) : Result<Map<string, Node>, Conflict list> =
    let names =
        Seq.append (Seq.append original.Keys mine.Keys) theirs.Keys
        |> Seq.distinct
        |> Seq.toArray
        |> Array.sortWith (fun a b -> System.String.Compare(a, b, System.StringComparison.Ordinal))

    let rec loop index acc conflicts =
        if index >= names.Length then
            if List.isEmpty conflicts then Ok acc else Error (List.rev conflicts)
        else
            let name = names.[index]
            let originalNode = Map.tryFind name original
            let mineNode = Map.tryFind name mine
            let theirsNode = Map.tryFind name theirs

            if mineNode = theirsNode then
                match mineNode with
                | Some node -> loop (index + 1) (Map.add name node acc) conflicts
                | None -> loop (index + 1) acc conflicts
            elif mineNode = originalNode then
                match theirsNode with
                | Some node -> loop (index + 1) (Map.add name node acc) conflicts
                | None -> loop (index + 1) acc conflicts
            elif theirsNode = originalNode then
                match mineNode with
                | Some node -> loop (index + 1) (Map.add name node acc) conflicts
                | None -> loop (index + 1) acc conflicts
            else
                match mineNode, theirsNode with
                | Some (Group mineGroup), Some (Group theirsGroup) ->
                    let originalGroup =
                        match originalNode with
                        | Some (Group group) -> group
                        | _ -> Map.empty
                    match mergeGroup (name :: path) originalGroup mineGroup theirsGroup with
                    | Ok merged -> loop (index + 1) (Map.add name (Group merged) acc) conflicts
                    | Error inner -> loop (index + 1) acc (inner @ conflicts)
                | _ ->
                    let conflict = { Path = List.rev (name :: path); Mine = mineNode; Theirs = theirsNode }
                    loop (index + 1) acc (conflict :: conflicts)

    loop 0 Map.empty []

let merge (original: Map<string, Node>) (myVersion: Map<string, Node>) (theirVersion: Map<string, Node>) : Result<Map<string, Node>, Conflict list> =
    mergeGroup [] original myVersion theirVersion
