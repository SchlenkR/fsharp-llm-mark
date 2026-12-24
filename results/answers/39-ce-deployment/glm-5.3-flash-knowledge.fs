module Solution

open Given

// The entries of a block are represented as a small tree so that
// statements, control flow and yield! can all be combined freely.

type Entry =
    | RegionEntry of string
    | ImageEntry of string
    | PortEntry of int
    | EnvEntry of string * string
    | ServiceEntry of Service
    | Entries of Entry list

let rec private flatten (entry: Entry) : Entry list =
    match entry with
    | Entries es -> List.collect flatten es
    | e -> [ e ]

// Builder for service "name" { ... }

type ServiceBuilder(name: string) =
    member _.Zero() : Entry = Entries []

    member _.Delay(body: unit -> Entry) : Entry = body ()
    member _.Delay(body: unit -> Service) : Entry = ServiceEntry(body ())

    member _.Combine(a: Entry, b: Entry) : Entry = Entries [ a; b ]
    member _.Combine(a: Service, b: Entry) : Entry = Entries [ ServiceEntry a; b ]
    member _.Combine(a: Entry, b: Service) : Entry = Entries [ a; ServiceEntry b ]
    member _.Combine(a: Service, b: Service) : Entry = Entries [ ServiceEntry a; ServiceEntry b ]

    member _.YieldFrom(items: Entry list) : Entry = Entries items
    member _.YieldFrom(items: Service list) : Entry = Entries [ for s in items -> ServiceEntry s ]

    member _.For(items: seq<'T>, body: 'T -> Entry) : Entry = Entries [ for x in items -> body x ]
    member _.For(items: seq<'T>, body: 'T -> Service) : Entry = Entries [ for x in items -> ServiceEntry(body x) ]

    // tolerated but meaningless inside a service block
    member _.Region(_: string) : Entry = Entries []

    member _.Image(image: string) : Entry = ImageEntry image
    member _.Port(portNumber: int) : Entry = PortEntry portNumber
    member _.Env(key: string, value: string) : Entry = EnvEntry(key, value)

    member _.Run(entries: Entry) : Service =
        let mutable image = name
        let mutable ports = []
        let mutable environment = Map.empty

        for entry in flatten entries do
            match entry with
            | ImageEntry i -> image <- i
            | PortEntry p -> ports <- ports @ [ p ]
            | EnvEntry (k, v) -> environment <- Map.add k v environment
            | _ -> ()

        { Name = name
          Image = image
          Ports = ports
          Environment = environment }

// Builder for deployment "name" { ... }

type DeploymentBuilder(name: string) =
    member _.Zero() : Entry = Entries []

    member _.Delay(body: unit -> Entry) : Entry = body ()
    member _.Delay(body: unit -> Service) : Entry = ServiceEntry(body ())

    member _.Combine(a: Entry, b: Entry) : Entry = Entries [ a; b ]
    member _.Combine(a: Service, b: Entry) : Entry = Entries [ ServiceEntry a; b ]
    member _.Combine(a: Entry, b: Service) : Entry = Entries [ a; ServiceEntry b ]
    member _.Combine(a: Service, b: Service) : Entry = Entries [ ServiceEntry a; ServiceEntry b ]

    member _.YieldFrom(items: Entry list) : Entry = Entries items
    member _.YieldFrom(items: Service list) : Entry = Entries [ for s in items -> ServiceEntry s ]

    member _.For(items: seq<'T>, body: 'T -> Entry) : Entry = Entries [ for x in items -> body x ]
    member _.For(items: seq<'T>, body: 'T -> Service) : Entry = Entries [ for x in items -> ServiceEntry(body x) ]

    member _.Region(region: string) : Entry = RegionEntry region
    member _.Image(image: string) : Entry = ImageEntry image
    member _.Port(portNumber: int) : Entry = PortEntry portNumber
    member _.Env(key: string, value: string) : Entry = EnvEntry(key, value)

    member _.Run(entries: Entry) : Deployment =
        let flat = flatten entries

        let region =
            flat
            |> List.tryPick (function RegionEntry r -> Some r | _ -> None)
            |> Option.defaultValue "eu"

        let services =
            flat
            |> List.choose (function ServiceEntry s -> Some s | _ -> None)

        { Name = name
          Region = region
          Services = services }

let service (name: string) = ServiceBuilder(name)
let deployment (name: string) = DeploymentBuilder(name)
