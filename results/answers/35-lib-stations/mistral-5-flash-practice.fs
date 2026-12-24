module Solution

open System
open FSharp.Data
open Given

type private StationJson =
    JsonProvider<"""[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false}]""">

let onlineStations (text: string) : Result<Station list, ReadError> =
    try
        let items = StationJson.Parse(text)

        let readItem position (item: StationJson.Root) =
            try
                let name = item.Name
                let online = item.Online

                if String.IsNullOrEmpty(name) then
                    Error(InvalidStation position)
                elif online then
                    Ok(Some { Name = name; Height = item.Height })
                else
                    Ok None
            with _ ->
                Error(InvalidStation position)

        let rec collect position remaining acc =
            match remaining with
            | [] -> Ok(List.rev acc)
            | item :: rest ->
                match readItem position item with
                | Error e -> Error e
                | Ok None -> collect (position + 1) rest acc
                | Ok(Some station) -> collect (position + 1) rest (station :: acc)

        collect 1 (Array.toList items) []
    with _ ->
        Error NotJson
