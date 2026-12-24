module Solution

open FSharp.Data
open Given

type private Stations = JsonProvider<"""[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false}]""">

let onlineStations text =
    try
        Stations.Parse text
        |> Array.filter _.Online
        |> Array.map (fun row -> { Name = row.Name; Height = row.Height })
        |> List.ofArray
        |> Ok
    with _ -> Error NotJson
