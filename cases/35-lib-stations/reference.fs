module Solution

open FSharp.Data
open Given

type private Stations = JsonProvider<"""[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false}]""">

let private attempt error read =
    try Ok (read ())
    with _ -> Error error

let private readStation index (row: Stations.Root) =
    let invalid = InvalidStation (index + 1)

    if row.Name = "" then
        Error invalid
    else
        attempt invalid (fun () -> row.Online)
        |> Result.map (fun online -> online, { Name = row.Name; Height = row.Height })

let private sequence results =
    List.foldBack
        (fun result rest -> Result.bind (fun value -> Result.map (fun values -> value :: values) rest) result)
        results
        (Ok [])

let onlineStations text =
    attempt NotJson (fun () -> Stations.Parse text)
    |> Result.bind (Seq.mapi readStation >> List.ofSeq >> sequence)
    |> Result.map (List.filter fst >> List.map snd)
