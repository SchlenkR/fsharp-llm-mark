module Solution

open Given

[<Literal>]
let private sampleJson =
    """[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false}]"""

type private Stations = JsonProvider<sampleJson>

let onlineStations (json: string) : Result<Station list, ReadError> =
    let parsed =
        try
            Ok (Stations.Parse(json))
        with _ ->
            Error NotJson

    match parsed with
    | Error e -> Error e
    | Ok stations ->
        let rec loop index (remaining: Stations.Root array) (acc: Station list) =
            match remaining with
            | [||] -> Ok (List.rev acc)
            | first :: rest ->
                let position = index + 1

                let stationResult =
                    try
                        let name = first.Name
                        let online = first.Online

                        if String.IsNullOrEmpty name then
                            Error (InvalidStation position)
                        elif online then
                            Ok { Name = name; Height = first.Height }
                        else
                            Ok None
                    with _ ->
                        Error (InvalidStation position)

                match stationResult with
                | Error e -> Error e
                | Ok None -> loop (index + 1) rest acc
                | Ok (Some station) -> loop (index + 1) rest (station :: acc)

        loop 0 stations [||]
