module Solution

open Given

type ServiceEntry =
    | Image of string
    | Port of int
    | Env of string * string

let image (value: string) : ServiceEntry = Image value
let port (value: int) : ServiceEntry = Port value
let env (key: string) (value: string) : ServiceEntry = Env(key, value)

type DeploymentItem =
    | RegionSetting of string
    | ServiceValue of Service

let region (value: string) : DeploymentItem = RegionSetting value

type ServiceBuilder(name: string) =
    member _.Yield(entry: ServiceEntry) : ServiceEntry list = [ entry ]

    member _.YieldFrom(entries: seq<ServiceEntry>) : ServiceEntry list =
        entries |> Seq.toList

    member _.Zero() : ServiceEntry list = []

    member _.Delay(f: unit -> ServiceEntry list) : ServiceEntry list = f ()

    member _.Combine(first: ServiceEntry list, second: ServiceEntry list) : ServiceEntry list =
        first @ second

    member _.For(source: seq<'T>, body: 'T -> ServiceEntry list) : ServiceEntry list =
        source
        |> Seq.collect body
        |> Seq.toList

    member _.Run(entries: ServiceEntry list) : Service =
        let mutable imageValue = name
        let mutable portsRev = []
        let mutable environment = Map.empty<string, string>

        for entry in entries do
            match entry with
            | Image value -> imageValue <- value
            | Port value -> portsRev <- value :: portsRev
            | Env(key, value) -> environment <- Map.add key value environment

        {
            Name = name
            Image = imageValue
            Ports = List.rev portsRev
            Environment = environment
        }

type DeploymentBuilder(name: string) =
    member _.Yield(item: DeploymentItem) : DeploymentItem list = [ item ]

    member _.Yield(service: Service) : DeploymentItem list =
        [ ServiceValue service ]

    member _.YieldFrom(services: seq<Service>) : DeploymentItem list =
        services
        |> Seq.map ServiceValue
        |> Seq.toList

    member _.Zero() : DeploymentItem list = []

    member _.Delay(f: unit -> DeploymentItem list) : DeploymentItem list = f ()

    member _.Combine(first: DeploymentItem list, second: DeploymentItem list) : DeploymentItem list =
        first @ second

    member _.For(source: seq<'T>, body: 'T -> DeploymentItem list) : DeploymentItem list =
        source
        |> Seq.collect body
        |> Seq.toList

    member _.Run(items: DeploymentItem list) : Deployment =
        let mutable regionValue = "eu"
        let services = ResizeArray<Service>()

        for item in items do
            match item with
            | RegionSetting value -> regionValue <- value
            | ServiceValue service -> services.Add(service)

        {
            Name = name
            Region = regionValue
            Services = List.ofSeq services
        }

let service (name: string) : ServiceBuilder = ServiceBuilder(name)
let deployment (name: string) : DeploymentBuilder = DeploymentBuilder(name)
