module Solution

open Given
open FSharp.Data

[<Literal>]
let private stationSample =
    """[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false},{}]"""

type private Stations = JsonProvider<stationSample>

let onlineStations (text: string) : Result<Station list, ReadError> =
    let parsed =
        try
            let stations = Stations.Parse text
            Ok(stations, stations.Length)
        with _ ->
            Error NotJson

    match parsed with
    | Error err -> Error err
    | Ok(stations, count) ->
        let rec loop position acc =
            if position >= count then
                Ok(List.rev acc)
            else
                let fields =
                    try
                        let item = stations.[position]
                        match item.Name, item.Online with
                        | Some name, Some online when not (System.String.IsNullOrEmpty(name)) ->
                            let height = if online then item.Height else None
                            Some(name, online, height)
                        | _ -> None
                    with _ ->
                        None

                match fields with
                | None -> Error(InvalidStation(position + 1))
                | Some(name, online, height) ->
                    if online then
                        loop (position + 1) ({ Name = name; Height = height } :: acc)
                    else
                        loop (position + 1) acc

        loop 0 []
