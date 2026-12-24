module Solution

open System
open FSharp.Data
open Given

type private WeatherStations =
    JsonProvider<"""[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false}]""", PreferOptionals=true>

let onlineStations (jsonText: string) : Result<Station list, ReadError> =
    try
        WeatherStations.Parse(jsonText)
        |> Seq.mapi (fun index station -> index + 1, station)
        |> Seq.fold
            (fun state (position, station) ->
                match state with
                | Error _ -> state
                | Ok stations ->
                    try
                        match station.Name, station.Online with
                        | Some name, Some online ->
                            if String.IsNullOrEmpty(name) then
                                Error (InvalidStation position)
                            elif not online then
                                Ok stations
                            else
                                Ok ({ Name = name; Height = station.Height } :: stations)
                        | _ ->
                            Error (InvalidStation position)
                    with _ ->
                        Error (InvalidStation position))
            (Ok [] : Result<Station list, ReadError>)
        |> Result.map List.rev
    with _ ->
        Error NotJson
