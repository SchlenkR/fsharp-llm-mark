module Solution

open Given

let private entriesOf node =
    match node with
    | Some (Group entries) -> entries
    | Some (Value _)
    | None -> Map.empty

let merge original mine theirs =
    let rec mergeEntries path original mine theirs =
        let names = [original; mine; theirs] |> List.collect (Map.keys >> List.ofSeq) |> List.distinct |> List.sort

        let results =
            names
            |> List.map (fun name ->
                let find = Map.tryFind name
                name, mergeNode (path @ [name]) (find original) (find mine) (find theirs))

        match results |> List.collect (function _, Error conflicts -> conflicts | _, Ok _ -> []) with
        | [] -> Ok (Map [for name, result in results do match result with Ok (Some node) -> name, node | _ -> ()])
        | conflicts -> Error (List.truncate 1 conflicts)

    and mergeNode path original mine theirs =
        match mine, theirs with
        | _ when mine = theirs || theirs = original -> Ok mine
        | _ when mine = original -> Ok theirs
        | Some (Group left), Some (Group right) ->
            mergeEntries path (entriesOf original) left right |> Result.map (Group >> Some)
        | _ -> Error [{ Path = path; Mine = mine; Theirs = theirs }]

    mergeEntries [] original mine theirs
