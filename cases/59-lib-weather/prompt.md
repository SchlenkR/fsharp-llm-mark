Read weather stations from JSON with the JSON type provider of FSharp.Data 8.2.0. Write onlineStations, which takes the JSON text and returns a Result with a Station list or a ReadError.

Use this sample for the provider. The text at run time is an array of such objects. The last object shows that every field can be missing:

```json
[{"name":"Harbour","online":true,"height":12},{"name":"Old Mill","online":false},{}]
```

- The result holds the stations that are online, in the order of the text. The height is optional.
- NotJson: the text is no valid JSON.
- InvalidStation: a station has no name, an empty name or no online field. This also counts for stations that are not online. The position counts from 1. The first such station is reported.
- The provided types stay inside your file. Write no parser and no JsonValue code of your own.

This file is compiled before yours. Open it and do not repeat its types:

```fsharp
module Given

type Station = {
    Name: string
    Height: int option
}

type ReadError =
    | NotJson
    | InvalidStation of position: int
```
