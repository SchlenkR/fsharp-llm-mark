module Solution

open Given
open FSharp.Data

type private Stations =
    JsonProvider<"""[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false},{}]""">

let onlineStations (text: string) : Result<Station list, ReadError> =
    let parsed =
        try
            Ok (Stations.Parse(text))
        with _ ->
            Error NotJson

    match parsed with
    | Error err -> Error err
    | Ok stations ->
        let rec loop index acc =
            if index >= stations.Length then
                Ok (List.rev acc)
            else
                let station = stations.[index]
                match station.Name, station.Online with
                | Some name, Some online when not (System.String.IsNullOrEmpty name) ->
                    if online then
                        let result : Station = { Name = name; Height = station.Height }
                        loop (index + 1) (result :: acc)
                    else
                        loop (index + 1) acc
                | _ ->
                    Error (InvalidStation (index + 1))
        loop 0 []
