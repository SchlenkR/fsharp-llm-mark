module Solution

open FSharp.Data
open Given

type Stations =
    JsonProvider<"""[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false},{}]""">

// Reads weather stations from JSON text and returns those that are online,
// or the position (1-based) of the first invalid station.
// A station is invalid when it has no name, an empty name or no online field.
let onlineStations (text: string) : Result<Station list, ReadError> =
    try
        let stations = Stations.Parse text

        let isValid (station: Stations.Root) =
            (match station.Name with
             | Some name -> name <> ""
             | None -> false)
            && station.Online.IsSome

        match
            stations
            |> Seq.indexed
            |> Seq.tryPick (fun (index, station) ->
                if isValid station then
                    None
                else
                    Some (InvalidStation (index + 1)))
        with
        | Some error -> Error error
        | None ->
            stations
            |> Seq.filter (fun station -> station.Online = Some true)
            |> Seq.map (fun station ->
                { Name = defaultArg station.Name ""
                  Height = station.Height })
            |> Seq.toList
            |> Ok
    with _ ->
        Error NotJson
