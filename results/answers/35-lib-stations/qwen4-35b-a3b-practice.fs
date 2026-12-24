module Solution

open Given
open FSharp.Data

type Stations =
    JsonProvider<"""[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false}]""">

let onlineStations (text: string) : Result<Station list, ReadError> =
    let doc =
        try
            Ok (Stations.Parse text)
        with _ ->
            Error NotJson

    match doc with
    | Error err -> Error err
    | Ok doc ->
        let rows = doc |> Seq.toArray

        let rec go i acc =
            if i > rows.Length then
                Ok (List.rev acc)
            else
                let row = rows.[i - 1]

                try
                    let name = row.Name
                    let online = row.Online

                    if name = "" then
                        Error (InvalidStation i)
                    else
                        let acc =
                            if online then
                                { Name = name; Height = row.Height } :: acc
                            else
                                acc

                        go (i + 1) acc
                with _ ->
                    Error (InvalidStation i)

        go 1 []
