module Solution

open FSharp.Data
open FSharp.Data.JsonExtensions
open Given

let onlineStations text =
    match JsonValue.TryParse text with
    | Some (JsonValue.Array rows) ->
        let read index row =
            match row with
            | JsonValue.Record _ when row.TryGetProperty("name").IsSome && row?name.AsString() <> "" && row.TryGetProperty("online").IsSome ->
                Ok (row?online.AsBoolean(), { Name = row?name.AsString(); Height = row.TryGetProperty "height" |> Option.map _.AsInteger() })
            | _ -> Error (InvalidStation (index + 1))

        let results = rows |> Array.mapi read

        match results |> Array.tryPick (function Error error -> Some error | Ok _ -> None) with
        | Some error -> Error error
        | None -> Ok [for result in results do match result with Ok (true, station) -> station | _ -> ()]
    | _ -> Error NotJson
