module Solution

open Given
open FSharp.Data

type StationDocument =
    JsonProvider<"""[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false}]""">

type StationValidationDocument =
    JsonProvider<"""[{"name":"Harbour","online":true,"height":12},{"online":false},{"name":"Old Mill"}]""">

let onlineStations (text: string) : Result<Station list, ReadError> =
    let parsed =
        try
            StationValidationDocument.Parse text
            |> Seq.toList
            |> Ok
        with _ ->
            Error NotJson

    match parsed with
    | Error error -> Error error
    | Ok candidates ->
        let rec validate position remaining =
            match remaining with
            | [] -> Ok ()
            | candidate :: rest ->
                match candidate.Name, candidate.Online with
                | Some name, Some _ when not (System.String.IsNullOrEmpty name) ->
                    validate (position + 1) rest
                | _ -> Error (InvalidStation position)

        match validate 1 candidates with
        | Error error -> Error error
        | Ok () ->
            try
                StationDocument.Parse text
                |> Seq.filter (fun station -> station.Online)
                |> Seq.map (fun station ->
                    { Name = station.Name
                      Height = station.Height } : Station)
                |> Seq.toList
                |> Ok
            with _ ->
                Error NotJson
