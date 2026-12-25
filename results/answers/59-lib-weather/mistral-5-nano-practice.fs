module Solution

open Given
open FSharp.Data

type StationDocument = JsonProvider<"""[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false},{}]""">

let onlineStations (text: string) : Result<Station list, ReadError> =
    let parsed =
        try
            Ok (StationDocument.Parse(text))
        with _ ->
            Error NotJson

    match parsed with
    | Error error -> Error error
    | Ok stations ->
        let rec loop index acc =
            if index = stations.Length then
                Ok (List.rev acc)
            else
                let current = stations.[index]
                let position = index + 1

                let read =
                    try
                        match current.Name, current.Online with
                        | Some name, Some online when not (System.String.IsNullOrEmpty(name)) ->
                            if online then
                                Ok (Some { Name = name; Height = current.Height })
                            else
                                Ok None
                        | _ ->
                            Error (InvalidStation position)
                    with _ ->
                        Error (InvalidStation position)

                match read with
                | Error error -> Error error
                | Ok None -> loop (index + 1) acc
                | Ok (Some station) -> loop (index + 1) (station :: acc)

        loop 0 []
