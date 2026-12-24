open Given

let station name height = { Name = name; Height = height }

equal (Ok [station "Harbour" (Some 12)]) Contract.sample
equal (Ok []) (onlineStations "[]")
equal
    (Ok [station "B" None; station "A" (Some -3)])
    (onlineStations """[{"name":"B","online":true},{"name":"C","online":false,"height":4},{"height":-3,"online":true,"name":"A"}]""")

for text in [""; "["; "online"; """[{"name":"A" "online":true}]"""] do
    equal (text, Error NotJson) (text, onlineStations text)

// The LLM does not see the checks from here on.

equal (Error (InvalidStation 1)) (onlineStations """[{"online":true}]""")
equal (Error (InvalidStation 1)) (onlineStations """[{"name":"","online":false}]""")
equal (Error (InvalidStation 2)) (onlineStations """[{"name":"A","online":true},{"name":"B"},{"online":true}]""")
equal (Error (InvalidStation 3)) (onlineStations """[{"name":"A","online":true},{"name":"B","online":true},{"online":false}]""")

equal false (uses "JsonRuntime." @ uses "JsonDocument." |> List.isEmpty)
equal [] (uses "JsonValue.Parse" @ uses "JsonSerializer")

let isProvided (it: Type) = it.FullName.StartsWith "FSharp.Data"
equal [] (typeof<Given.Station>.Assembly.GetExportedTypes() |> Seq.collect _.GetMethods() |> Seq.filter (_.ReturnType >> isProvided) |> Seq.map _.Name |> List.ofSeq)
