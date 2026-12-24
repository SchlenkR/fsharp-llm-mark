module Solution

open Given
open FSharp.Data

[<Literal>]
let private SampleJson =
    """[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false}]"""

[<Literal>]
let private PresenceJson =
    """[{"name":"Harbour"},{"online":true}]"""

type private WeatherStations = JsonProvider<SampleJson>
type private StationPresence = JsonProvider<PresenceJson>

let onlineStations (text: string) : Result<Station list, ReadError> =
    try
        let sources = WeatherStations.Parse(text) |> Seq.toList
        let presence = StationPresence.Parse(text) |> Seq.toList

        let rec loop position sources presence acc =
            match sources, presence with
            | [], [] ->
                Ok (List.rev acc)
            | source :: remainingSources, p :: remainingPresence ->
                match p.Name, p.Online with
                | Some name, Some online when not (System.String.IsNullOrEmpty(name)) ->
                    let acc =
                        if online then
                            { Name = name; Height = source.Height } :: acc
                        else
                            acc

                    loop (position + 1) remainingSources remainingPresence acc
                | _ ->
                    Error (InvalidStation position)
            | _ ->
                Error NotJson

        loop 1 sources presence []
    with _ ->
        Error NotJson
