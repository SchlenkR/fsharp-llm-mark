module Solution

open System
open FSharp.Data
open Given

type private StationsJson =
    JsonProvider<
        """[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false},{}]""",
        SampleIsList = true>

let private readString (value: 'a) =
    match box value with
    | null -> None
    | :? string as text -> Some text
    | :? (string option) as text -> text
    | _ -> None

let private readBool (value: 'a) =
    match box value with
    | :? bool as flag -> Some flag
    | :? (bool option) as flag -> flag
    | _ -> None

let private readInt (value: 'a) =
    match box value with
    | :? int as number -> Some number
    | :? (int option) as number -> number
    | _ -> None

let onlineStations (text: string) : Result<Station list, ReadError> =
    let parsed =
        try
            Ok (StationsJson.Parse text |> Seq.toList)
        with
        | _ -> Error NotJson

    match parsed with
    | Error error -> Error error
    | Ok stations ->
        let rec loop position remaining acc =
            match remaining with
            | [] -> Ok (List.rev acc)
            | current :: rest ->
                match readString current.Name, readBool current.Online with
                | Some name, Some isOnline when not (String.IsNullOrEmpty name) ->
                    let nextAcc =
                        if isOnline then
                            let station: Station =
                                { Name = name
                                  Height = readInt current.Height }
                            station :: acc
                        else
                            acc

                    loop (position + 1) rest nextAcc
                | _ -> Error (InvalidStation position)

        loop 1 stations []
