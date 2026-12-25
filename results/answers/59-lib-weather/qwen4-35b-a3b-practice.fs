module Solution

open Given
open FSharp.Data

// The JSON type provider infers a root type for the array of station objects.
// Because the sample contains an object with no fields ({}), every property
// (Name, Online, Height) is inferred as an option. StationDoc.Parse returns the
// elements directly as an array of the nested Root type.
type StationDoc = JsonProvider<"""[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false},{}]""">

/// Parses the JSON text and returns the stations that are online, in the order
/// of the text. The height is optional. Returns NotJson when the text is not
/// valid JSON, or InvalidStation (1-based position of the first offending
/// station) when a station has no name, an empty name or no online field.
let onlineStations (text: string) : Result<Station list, ReadError> =
    try
        let items = StationDoc.Parse text

        let rec loop (i: int) (acc: Station list) =
            if i >= items.Length then
                Ok (List.rev acc)
            else
                let item = items.[i]

                match item.Name, item.Online with
                | Some name, Some online when name <> "" ->
                    let acc' =
                        if online then
                            { Name = name; Height = item.Height } :: acc
                        else
                            acc

                    loop (i + 1) acc'
                | _ -> Error (InvalidStation (i + 1))

        loop 0 []
    with _ -> Error NotJson
