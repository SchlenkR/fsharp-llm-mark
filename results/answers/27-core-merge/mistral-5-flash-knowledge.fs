module Solution

open System
open Given

let merge
    (original: Map<string, Node>)
    (mine: Map<string, Node>)
    (theirs: Map<string, Node>)
    : Result<Map<string, Node>, Conflict list> =

    let rec mergeGroups
        (path: string list)
        (original: Map<string, Node>)
        (mine: Map<string, Node>)
        (theirs: Map<string, Node>)
        : Result<Map<string, Node>, Conflict list> =

        let keys (nodes: Map<string, Node>) =
            nodes |> Map.toSeq |> Seq.map fst |> Set.ofSeq

        let names =
            Set.union (Set.union (keys original) (keys mine)) (keys theirs)
            |> Set.toList
            |> List.sortWith (fun left right ->
                StringComparer.Ordinal.Compare(left, right))

        let applyEntry name node merged =
            match node with
            | Some value -> Map.add name value merged
            | None -> Map.remove name merged

        let rec loop remaining merged conflicts =
            match remaining with
            | [] ->
                if List.isEmpty conflicts then
                    Ok merged
                else
                    Error (List.rev conflicts)
            | name :: rest ->
                let before = Map.tryFind name original
                let myNode = Map.tryFind name mine
                let theirNode = Map.tryFind name theirs

                if myNode = theirNode then
                    loop rest (applyEntry name myNode merged) conflicts
                elif myNode = before then
                    loop rest (applyEntry name theirNode merged) conflicts
                elif theirNode = before then
                    loop rest (applyEntry name myNode merged) conflicts
                else
                    match myNode, theirNode with
                    | Some (Group myGroup), Some (Group theirGroup) ->
                        let originalGroup =
                            match before with
                            | Some (Group group) -> group
                            | _ -> Map.empty

                        match mergeGroups (name :: path) originalGroup myGroup theirGroup with
                        | Ok group ->
                            loop rest (Map.add name (Group group) merged) conflicts
                        | Error nestedConflicts ->
                            loop rest merged (List.revAppend nestedConflicts conflicts)
                    | _ ->
                        let conflict = {
                            Path = List.rev (name :: path)
                            Mine = myNode
                            Theirs = theirNode
                        }
                        loop rest merged (conflict :: conflicts)

        loop names Map.empty []

    mergeGroups [] original mine theirs
