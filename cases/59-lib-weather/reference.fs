module Solution

open FSharp.Data
open Given

type private Stations = JsonProvider<"""[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false},{}]""">

let private tryParse text =
    try Ok (Stations.Parse text)
    with _ -> Error NotJson

let private readStation index (row: Stations.Root) =
    match row.Name, row.Online with
    | Some name, Some online when name <> "" -> Ok (online, { Name = name; Height = row.Height })
    | _ -> Error (InvalidStation (index + 1))

let private sequence results =
    List.foldBack (fun result rest -> Result.bind (fun value -> Result.map (fun values -> value :: values) rest) result) results (Ok [])

let onlineStations text =
    tryParse text
    |> Result.bind (List.ofArray >> List.mapi readStation >> sequence)
    |> Result.map (List.filter fst >> List.map snd)
