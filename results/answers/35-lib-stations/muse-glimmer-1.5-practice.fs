module Solution

open FSharp.Data
open Given

type Stations =
    JsonProvider<"""[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false},{"online":true},{"name":"X"}]""">

let onlineStations (text: string) : Result<Station list, ReadError> =
    try
        let parsed = Stations.Parse(text)
        let rec loop idx acc (items: Stations.Root array) =
            if idx >= items.Length then
                Ok (List.rev acc)
            else
                let item = items.[idx]
                match item.Name, item.Online with
                | Some name, Some online when name <> "" ->
                    let acc' =
                        if online then
                            { Name = name; Height = item.Height } :: acc
                        else
                            acc
                    loop (idx + 1) acc' items
                | _ -> Error (InvalidStation (idx + 1))
        loop 0 [] parsed
    with _ -> Error NotJson
