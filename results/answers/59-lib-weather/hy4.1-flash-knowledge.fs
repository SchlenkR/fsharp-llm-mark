module Solution

open System
open Given
open FSharp.Data

type private WeatherStationsJson =
    JsonProvider<"""[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false},{}]""", PreferOptionals = true>

let onlineStations (jsonText: string) : Result<Station list, ReadError> =
    let parsed =
        try Ok (WeatherStationsJson.Parse(jsonText))
        with _ -> Error NotJson

    match parsed with
    | Error err -> Error err
    | Ok stations when isNull (box stations) -> Error NotJson
    | Ok stations ->
        let rec loop index acc =
            if index >= stations.Length then
                Ok (List.rev acc)
            else
                let position = index + 1
                let validStation =
                    try
                        let station = stations.[index]
                        match station.Name, station.Online with
                        | Some name, Some online when not (String.IsNullOrEmpty name) ->
                            Some (name, online, if online then station.Height else None)
                        | _ -> None
                    with
                    | _ -> None

                match validStation with
                | None -> Error (InvalidStation position)
                | Some (name, online, height) ->
                    let acc' =
                        if online then
                            { Name = name; Height = height } :: acc
                        else
                            acc

                    loop (index + 1) acc'

        loop 0 []
