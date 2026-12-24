module Solution

open Given

type Entry =
    | ERegion of string
    | EImage of string
    | EPort of int
    | EEnv of string * string
    | ESvc of Service

let region (value: string) : Entry = ERegion value
let image (value: string) : Entry = EImage value
let port (value: int) : Entry = EPort value
let env (key: string) (value: string) : Entry = EEnv (key, value)

type Entries = Entry list

type BlockBuilder() =
    member _.Yield(entry: Entry) : Entries = [entry]
    member _.Yield(service: Service) : Entries = [ESvc service]
    member _.YieldFrom(entries: seq<Entry>) : Entries = List.ofSeq entries
    member _.YieldFrom(services: seq<Service>) : Entries = services |> Seq.map ESvc |> List.ofSeq
    member _.Zero() : Entries = []
    member _.Combine(first: Entries, rest: Entries) : Entries = first @ rest
    member _.Delay(body: unit -> Entries) : Entries = body ()
    member _.For(items: seq<'a>, body: 'a -> Entries) : Entries =
        Seq.collect body items |> List.ofSeq
    member _.While(condition: unit -> bool, body: Entries) : Entries =
        let mutable all = []
        while condition () do all <- all @ body
        all
    member _.TryWith(body: Entries, handler: exn -> Entries) : Entries =
        try body with error -> handler error
    member _.TryFinally(body: Entries, compensation: unit -> unit) : Entries =
        try body finally compensation ()
    member _.Using(resource: 'T, body: 'T -> Entries) : Entries when 'T :> System.IDisposable =
        try body resource finally resource.Dispose()

type DeploymentBuilder(name: string) =
    inherit BlockBuilder()

    member _.Run(entries: Entries) : Deployment =
        let mutable region = ""
        let mutable defaultImage = None
        let mutable defaultPorts = []
        let mutable defaultEnv = Map.empty<string, string>
        let mutable services = []

        for entry in entries do
            match entry with
            | ERegion r -> region <- r
            | EImage i -> defaultImage <- Some i
            | EPort p -> defaultPorts <- defaultPorts @ [p]
            | EEnv (k, v) -> defaultEnv <- Map.add k v defaultEnv
            | ESvc s ->
                let img =
                    match defaultImage with
                    | Some i when s.Image = s.Name -> i
                    | _ -> s.Image
                let ports = defaultPorts @ s.Ports
                let environment =
                    Map.fold (fun acc k v ->
                        if Map.containsKey k acc then acc else Map.add k v acc) s.Environment defaultEnv
                services <- services @ [{ s with Image = img; Ports = ports; Environment = environment }]

        { Name = name; Region = region; Services = services }

type ServiceBuilder(name: string) =
    inherit BlockBuilder()

    member _.Run(entries: Entries) : Service =
        let mutable image = None
        let mutable ports = []
        let mutable variables = []

        for entry in entries do
            match entry with
            | EImage i -> image <- Some i
            | EPort p -> ports <- ports @ [p]
            | EEnv (k, v) -> variables <- variables @ [k, v]
            | _ -> ()

        { Name = name
          Image = defaultArg image name
          Ports = ports
          Environment = Map.ofList variables }

let deployment (name: string) = DeploymentBuilder(name)
let service (name: string) = ServiceBuilder(name)
