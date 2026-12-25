module Solution

open System
open FSharp.Data
open Given

type StationJson = JsonProvider<"""[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false},{}]""">

let onlineStations (text: string) : Result<Station list, ReadError> =
    let parsed =
        try
            StationJson.Parse(text) |> Seq.toList |> Ok
        with _ ->
            Error (ReadError.NotJson)

    match parsed with
    | Error error ->
        Error error
    | Ok stations ->
        let rec loop position remaining acc =
            match remaining with
            | [] ->
                Ok (List.rev acc)
            | station :: rest ->
                match station.Name, station.Online with
                | Some name, Some online when not (String.IsNullOrEmpty name) ->
                    let acc =
                        if online then
                            let current : Station =
                                { Name = name
                                  Height = station.Height }
                            current :: acc
                        else
                            acc
                    loop (position + 1) rest acc
                | _ ->
                    Error (ReadError.InvalidStation position)

        loop 1 stations []
