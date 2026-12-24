module Solution

open FSharp.Data
open Given

type private WeatherStations =
    JsonProvider<"""[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false}]""">

let onlineStations (text: string) : Result<Station list, ReadError> =
    let parsed =
        try
            Ok (WeatherStations.Parse text)
        with _ ->
            Error NotJson

    match parsed with
    | Error e -> Error e
    | Ok stations ->
        let rec loop index acc (items: WeatherStations.Root array) =
            if index >= items.Length then
                Ok (List.rev acc)
            else
                let item = items.[index]
                let position = index + 1

                let name, online =
                    try
                        Some item.Name, Some item.Online
                    with _ ->
                        None, None

                match name, online with
                | Some n, Some isOnline when not (System.String.IsNullOrEmpty n) ->
                    let acc' =
                        if isOnline then
                            { Name = n; Height = item.Height } :: acc
                        else
                            acc

                    loop (index + 1) acc' items
                | _ ->
                    Error (InvalidStation position)

        loop 0 [] stations
