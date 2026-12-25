module Solution

open Given
open FSharp.Data

type private StationJson =
    JsonProvider<"""[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false},{}]""">

let onlineStations (text: string) : Result<Station list, ReadError> =
    try
        let input = StationJson.Parse(text)
        let rec readStations position (remaining: StationJson.Root list) (acc: Station list) =
            match remaining with
            | [] -> Ok(List.rev acc)
            | station :: rest ->
                match station.Name, station.Online with
                | Some name, Some online when not (System.String.IsNullOrEmpty(name)) ->
                    if online then
                        let station' = { Name = name; Height = station.Height }
                        readStations (position + 1) rest (station' :: acc)
                    else
                        readStations (position + 1) rest acc
                | _ -> Error(InvalidStation position)

        readStations 1 (Seq.toList input) []
    with _ ->
        Error NotJson
