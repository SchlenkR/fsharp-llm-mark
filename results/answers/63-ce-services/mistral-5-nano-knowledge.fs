module Solution

open Given

type ServiceEntry =
    | ImageEntry of string
    | PortEntry of int
    | EnvEntry of string * string

type DeploymentEntry =
    | RegionEntry of string
    | AddService of Service

let image (value: string) : ServiceEntry = ImageEntry value
let port (value: int) : ServiceEntry = PortEntry value
let env (key: string) (value: string) : ServiceEntry = EnvEntry(key, value)
let region (value: string) : DeploymentEntry = RegionEntry value

type ServiceBuilder(name: string) =
    member _.Yield(entry: ServiceEntry) : ServiceEntry list = [ entry ]
    member _.YieldFrom(entries: seq<ServiceEntry>) : ServiceEntry list =
        List.ofSeq entries
    member _.Delay(body: unit -> ServiceEntry list) : ServiceEntry list = body()
    member _.Combine(first: ServiceEntry list, second: ServiceEntry list) : ServiceEntry list =
        first @ second
    member _.Zero() : ServiceEntry list = []
    member _.For(source: seq<'T>, body: 'T -> ServiceEntry list) : ServiceEntry list =
        List.collect body (List.ofSeq source)
    member _.Run(entries: ServiceEntry list) : Service =
        let mutable currentImage = name
        let mutable ports: int list = []
        let mutable environment = Map.empty<string, string>

        for entry in entries do
            match entry with
            | ImageEntry value -> currentImage <- value
            | PortEntry value -> ports <- value :: ports
            | EnvEntry(key, value) -> environment <- Map.add key value environment

        { Name = name
          Image = currentImage
          Ports = List.rev ports
          Environment = environment }

let service (name: string) : ServiceBuilder = ServiceBuilder(name)

type DeploymentBuilder(name: string) =
    member _.Yield(entry: DeploymentEntry) : DeploymentEntry list = [ entry ]
    member _.Yield(finished: Service) : DeploymentEntry list = [ AddService finished ]
    member _.YieldFrom(services: seq<Service>) : DeploymentEntry list =
        services
        |> Seq.map (fun finished -> AddService finished)
        |> List.ofSeq
    member _.Delay(body: unit -> DeploymentEntry list) : DeploymentEntry list = body()
    member _.Combine(first: DeploymentEntry list, second: DeploymentEntry list) : DeploymentEntry list =
        first @ second
    member _.Zero() : DeploymentEntry list = []
    member _.For(source: seq<'T>, body: 'T -> DeploymentEntry list) : DeploymentEntry list =
        List.collect body (List.ofSeq source)
    member _.Run(entries: DeploymentEntry list) : Deployment =
        let mutable currentRegion = "eu"
        let mutable services: Service list = []

        for entry in entries do
            match entry with
            | RegionEntry value -> currentRegion <- value
            | AddService finished -> services <- finished :: services

        { Name = name
          Region = currentRegion
          Services = List.rev services }

let deployment (name: string) : DeploymentBuilder = DeploymentBuilder(name)
