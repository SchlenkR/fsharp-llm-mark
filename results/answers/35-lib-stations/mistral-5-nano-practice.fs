module Solution

open FSharp.Data
open Given

type StationJson =
    JsonProvider<
        """[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false}]""",
        SampleIsList = true
    >

let onlineStations (text: string) : Result<Station list, ReadError> =
    let stations =
        try
            use document = System.Text.Json.JsonDocument.Parse(text)
            StationJson.ParseList text |> Ok
        with _ ->
            Error NotJson

    match stations with
    | Error error -> Error error
    | Ok rows ->
        let rec read position acc =
            if position > rows.Length then
                Ok(List.rev acc)
            else
                let row = rows.[position - 1]

                try
                    let name = row.Name
                    let online = row.Online

                    if System.String.IsNullOrEmpty name then
                        Error(InvalidStation position)
                    elif online then
                        let station = { Name = name; Height = row.Height }
                        read (position + 1) (station :: acc)
                    else
                        read (position + 1) acc
                with _ ->
                    Error(InvalidStation position)

        read 1 []
