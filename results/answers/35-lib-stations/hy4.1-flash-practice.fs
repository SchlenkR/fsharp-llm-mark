module Solution

open System
open Given
open FSharp.Data

type private Stations =
    JsonProvider<"""[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false}]""">

let onlineStations (text: string) : Result<Station list, ReadError> =
    let parsed =
        try
            Ok(Stations.Parse(text))
        with _ ->
            Error NotJson

    match parsed with
    | Error error -> Error error
    | Ok stations ->
        let rec loop index acc =
            if index >= stations.Length then
                Ok(List.rev acc)
            else
                let station = stations.[index]
                let name =
                    try
                        let value = station.Name
                        if String.IsNullOrEmpty(value) then None else Some value
                    with _ ->
                        None
                let isOnline =
                    try
                        Some station.Online
                    with _ ->
                        None

                match name, isOnline with
                | Some stationName, Some online ->
                    let height =
                        try
                            station.Height
                        with _ ->
                            None
                    let acc' =
                        if online then
                            { Name = stationName; Height = height } :: acc
                        else
                            acc
                    loop (index + 1) acc'
                | _ ->
                    Error(InvalidStation(index + 1))

        loop 0 []
