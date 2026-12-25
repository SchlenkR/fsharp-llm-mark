module Solution

open System
open FSharp.Data
open Given

type Stations =
    JsonProvider<"""[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false},{}]""">

let onlineStations (text: string) : Result<Station list, ReadError> =
    try
        let parsed = Stations.Parse(text)

        let rec loop index (items: Stations.Root array) acc =
            if index >= items.Length then
                Ok (List.rev acc)
            else
                let item = items.[index]

                match item.Name, item.Online with
                | None, _ -> Error (InvalidStation (index + 1))
                | Some name, None -> Error (InvalidStation (index + 1))
                | Some name, Some online ->
                    if String.IsNullOrEmpty name then
                        Error (InvalidStation (index + 1))
                    elif online then
                        loop (index + 1) items ({ Name = name; Height = item.Height } :: acc)
                    else
                        loop (index + 1) items acc

        loop 0 parsed []
    with _ ->
        Error NotJson
