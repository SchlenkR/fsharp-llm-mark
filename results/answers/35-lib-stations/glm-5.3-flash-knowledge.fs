module Solution

open System
open Given
open FSharp.Data

type private Stations =
    JsonProvider<"""[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false}]""">

let onlineStations (text: string) : Result<Station list, ReadError> =
    let parsed =
        try Ok (Stations.Parse text)
        with _ -> Error NotJson

    match parsed with
    | Error e -> Error e
    | Ok stations ->
        let online = ResizeArray<Station>()
        let mutable firstInvalid = None

        stations
        |> Seq.iteri (fun index station ->
            if firstInvalid.IsNone then
                try
                    let name = station.Name
                    if String.IsNullOrWhiteSpace name then
                        firstInvalid <- Some (index + 1)
                    else
                        let isOnline = station.Online
                        if isOnline then
                            online.Add { Name = name; Height = station.Height }
                with _ ->
                    firstInvalid <- Some (index + 1))

        match firstInvalid with
        | Some position -> Error (InvalidStation position)
        | None -> Ok (List.ofSeq online)
