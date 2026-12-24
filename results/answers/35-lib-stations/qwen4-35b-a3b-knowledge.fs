module Solution

open System
open Given
open FSharp.Data

internal type WeatherStationSample =
    JsonProvider<"""[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false}]""">

let private collect (items: Result<Station option, ReadError> []) : Result<Station list, ReadError> =
    let rec loop (acc: Station list) = function
        | [] -> Ok (List.rev acc)
        | Error error :: _ -> Error error
        | Ok (Some station) :: rest -> loop (station :: acc) rest
        | Ok None :: rest -> loop acc rest
    loop [] (Array.toList items)

let onlineStations (json: string) : Result<Station list, ReadError> =
    let parsed =
        try
            Ok (WeatherStationSample.Parse json)
        with
        | _ -> Error NotJson
    match parsed with
    | Error error -> Error error
    | Ok stations ->
        stations
        |> Array.ofSeq
        |> Array.mapi (fun index station ->
            try
                let name = station.name
                if String.IsNullOrEmpty name then
                    Error (InvalidStation (index + 1))
                elif not station.online then
                    Ok None
                else
                    Ok (Some { Station.Name = name; Height = station.height })
            with
            | _ -> Error (InvalidStation (index + 1)))
        |> collect
