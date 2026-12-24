module Solution

open FSharp.Data
open Given

type private StationsJson =
    JsonProvider<"""[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false},{"height":1}]""">

let onlineStations (text: string) : Result<Station list, ReadError> =
    try
        let samples = StationsJson.Parse(text)
        let folder (acc: Result<Station list, ReadError>) (i, s: StationsJson.Root) =
            match acc with
            | Error e -> Error e
            | Ok stations ->
                let name = s.Name
                let online = s.Online
                match name, online with
                | None, _ -> Error (InvalidStation (i + 1))
                | Some "", _ -> Error (InvalidStation (i + 1))
                | _, None -> Error (InvalidStation (i + 1))
                | Some n, Some o ->
                    if o then
                        Ok (stations @ [ { Name = n; Height = s.Height } ])
                    else Ok stations
        samples
        |> Seq.indexed
        |> Seq.fold folder (Ok [])
    with _ ->
        Error NotJson
