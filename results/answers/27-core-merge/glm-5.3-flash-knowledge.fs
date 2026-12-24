module Solution

open Given

let rec merge (original: Map<string, Node>) (mine: Map<string, Node>) (theirs: Map<string, Node>)
    : Result<Map<string, Node>, Conflict list> =

    let keys =
        Seq.append original.Keys (Seq.append mine.Keys theirs.Keys)
        |> Set.ofSeq

    let results =
        keys
        |> Seq.map (fun key ->
            let o = original.TryGetValue key
            let m = mine.TryGetValue key
            let t = theirs.TryGetValue key

            if m = t then Ok (key, m)
            elif m = o then Ok (key, t)
            elif t = o then Ok (key, m)
            else
                match m, t with
                | Some (Group mg), Some (Group tg) ->
                    let og =
                        match o with
                        | Some (Group og) -> og
                        | _ -> Map.empty
                    match merge og mg tg with
                    | Ok merged -> Ok (key, Some (Group merged))
                    | Error conflicts ->
                        Error (conflicts |> List.map (fun c -> { c with Path = key :: c.Path }))
                | _ ->
                    Error [{ Path = [key]; Mine = m; Theirs = t }])

    let oks = System.Collections.Generic.List<string * Node option>()
    let errs = System.Collections.Generic.List<Conflict list>()

    for r in results do
        match r with
        | Ok (k, v) -> oks.Add (k, v)
        | Error cs -> errs.Add cs

    if errs.Count = 0 then
        oks
        |> Seq.choose (fun (k, v) -> v |> Option.map (fun n -> (k, n)))
        |> Map.ofSeq
        |> Ok
    else
        errs
        |> Seq.collect id
        |> List.ofSeq
        |> Error
