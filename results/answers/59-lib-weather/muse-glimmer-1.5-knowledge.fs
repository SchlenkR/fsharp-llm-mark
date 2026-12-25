module Solution

open Given
open FSharp.Data

[<Literal>]
let private sampleJson =
    """[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false},{}]"""

type private Stations = JsonProvider<sampleJson>

let onlineStations (text: string) : Result<Station list, ReadError> =
    try
        let stations = Stations.Parse(text)

        let isInvalid station =
            match station.Name, station.Online with
            | None, _
            | Some "", _
            | _, None -> true
            | _ -> false

        match Array.tryFindIndex isInvalid stations with
        | Some index -> Error (InvalidStation (index + 1))
        | None ->
            stations
            |> Array.filter (fun station -> station.Online = Some true)
            |> Array.map (fun station -> { Name = station.Name.Value; Height = station.Height })
            |> Array.toList
            |> Ok
    with
    | _ -> Error NotJson
