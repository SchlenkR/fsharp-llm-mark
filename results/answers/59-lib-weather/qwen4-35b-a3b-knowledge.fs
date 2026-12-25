module Solution

open Given
open FSharp.Data

type WeatherStationSample =
    JsonProvider<"""[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false},{}]""" >

let private parseStations (text: string) : Result<WeatherStationSample.Row array, ReadError> =
    try
        WeatherStationSample.Parse(text).Root |> Ok
    with
    | :? System.Exception -> Error NotJson

let private readStation (row: WeatherStationSample.Row) : (string * bool * int option) option =
    match row.name, row.online with
    | Some name, Some online when not (System.String.IsNullOrEmpty name) -> Some (name, online, row.height)
    | _ -> None

let onlineStations (text: string) : Result<Station list, ReadError> =
    match parseStations text with
    | Error error -> Error error
    | Ok rows ->
        let positioned = rows |> Array.mapi (fun index row -> (index + 1, readStation row))

        let firstInvalid =
            positioned
            |> Array.tryPick (fun (position, station) ->
                match station with
                | None -> Some (InvalidStation position)
                | Some _ -> None)

        match firstInvalid with
        | Some error -> Error error
        | None ->
            Ok (positioned
                |> Array.choose (fun (_, station) -> station)
                |> Array.filter (fun (_, online, _) -> online)
                |> Array.map (fun (name, _, height) -> { Name = name; Height = height })
                |> Array.toList)
