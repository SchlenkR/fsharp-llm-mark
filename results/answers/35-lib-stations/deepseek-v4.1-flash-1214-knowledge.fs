module Solution

open FSharp.Data
open Given

type private WeatherJson =
    JsonProvider<""" [{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false}] """>

let onlineStations (text: string) : Result<Station list, ReadError> =
    let parsed =
        try
            Ok (WeatherJson.Parse(text))
        with _ ->
            Error NotJson

    match parsed with
    | Error e -> Error e
    | Ok stations ->
        let rec loop i acc =
            if i >= stations.Length then
                Ok (List.rev acc)
            else
                let station = stations.[i]
                let validated =
                    try
                        let name = station.Name
                        let online = station.Online
                        if System.String.IsNullOrEmpty(name) then
                            Error ()
                        else
                            Ok (name, online, station.Height)
                    with _ ->
                        Error ()

                match validated with
                | Error () -> Error (InvalidStation (i + 1))
                | Ok (name, online, height) ->
                    if online then
                        loop (i + 1) ({ Name = name; Height = height } :: acc)
                    else
                        loop (i + 1) acc

        loop 0 []
