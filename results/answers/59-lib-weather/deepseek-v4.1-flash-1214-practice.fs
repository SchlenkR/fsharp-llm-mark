module Solution

open Given
open FSharp.Data

type private Weather = JsonProvider<"""[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false},{}]""">

let onlineStations (text: string) : Result<Station list, ReadError> =
    let parsed =
        try Ok (Weather.Parse(text))
        with _ -> Error NotJson

    match parsed with
    | Error e -> Error e
    | Ok items ->
        let rec loop index acc =
            if index >= items.Length then
                Ok (List.rev acc)
            else
                let item = items.[index]
                let position = index + 1

                match item.Name, item.Online with
                | Some name, Some online when not (System.String.IsNullOrEmpty name) ->
                    let acc =
                        if online then
                            { Name = name; Height = item.Height } :: acc
                        else
                            acc

                    loop (index + 1) acc
                | _ -> Error (InvalidStation position)

        loop 0 []
