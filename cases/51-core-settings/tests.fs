open Given

let group entries = Group (Map entries)
let merge original mine theirs = merge (Map original) (Map mine) (Map theirs)

equal
    (Ok (Map ["title", Value "Store"; "mail", group ["host", Value "b"; "port", Value "587"]]))
    Contract.merged

equal (Ok (Map ["b", Value "2"; "c", Value "3"])) (merge ["a", Value "1"; "b", Value "2"] ["b", Value "2"] ["a", Value "1"; "b", Value "2"; "c", Value "3"])
equal (Ok Map.empty) (merge ["a", Value "1"] [] [])
equal
    (Ok (Map ["new", group ["x", Value "1"; "y", Value "2"]]))
    (merge [] ["new", group ["x", Value "1"]] ["new", group ["y", Value "2"]])
equal
    (Ok (Map ["a", group ["x", Value "1"; "y", Value "2"]]))
    (merge ["a", Value "0"] ["a", group ["x", Value "1"]] ["a", group ["y", Value "2"]])

// The LLM does not see the checks from here on.

equal (Ok (Map ["a", group []])) (merge ["a", group ["x", Value "1"; "y", Value "1"]] ["a", group ["x", Value "1"]] ["a", group ["y", Value "1"]])
equal
    (Error [
        { Path = ["a"]; Mine = None; Theirs = Some (Value "2") }
        { Path = ["b"; "c"; "Z"]; Mine = Some (Value "1"); Theirs = Some (group []) }
        { Path = ["b"; "c"; "d"]; Mine = Some (Value "1"); Theirs = Some (Value "2") }
        { Path = ["b"; "x"]; Mine = Some (group []); Theirs = None }
        { Path = ["c"]; Mine = Some (Value "3"); Theirs = Some (Value "4") }
    ])
    (merge
        ["a", Value "1"; "b", group ["x", Value "0"; "c", group ["d", Value "0"]]; "c", Value "0"]
        ["b", group ["x", group []; "c", group ["d", Value "1"; "Z", Value "1"]]; "c", Value "3"]
        ["a", Value "2"; "b", group ["c", group ["d", Value "2"; "Z", group []]]; "c", Value "4"; "e", Value "5"])

let rec anyEntries depth (random: Random) =
    [ for name in ["a"; "B"; "c"] do
        match random.Next(if depth = 0 then 3 else 5) with
        | 0 -> ()
        | 1 -> name, Value "1"
        | 2 -> name, Value "2"
        | _ -> name, group (anyEntries (depth - 1) random) ]

samples 300 (fun random -> anyEntries 2 random, anyEntries 2 random, anyEntries 2 random) (fun (original, mine, theirs) ->
    equal (Ok (Map theirs)) (merge original original theirs)
    equal (Ok (Map mine)) (merge original mine original)
    equal (Ok (Map mine)) (merge original mine mine)
    let swapped conflict = { conflict with Mine = conflict.Theirs; Theirs = conflict.Mine }
    equal (merge original mine theirs) (merge original theirs mine |> Result.mapError (List.map swapped)))

// Removing a group that the other side has changed is a conflict, and so is replacing it by a value.
let before, after = group ["x", Value "1"], group ["x", Value "2"]
equal (Error [{ Path = ["a"]; Mine = None; Theirs = Some after }]) (merge ["a", before] [] ["a", after])
equal (Error [{ Path = ["a"]; Mine = Some after; Theirs = None }]) (merge ["a", before] ["a", after] [])
equal (Error [{ Path = ["a"]; Mine = Some (Value "3"); Theirs = Some after }]) (merge ["a", before] ["a", Value "3"] ["a", after])
