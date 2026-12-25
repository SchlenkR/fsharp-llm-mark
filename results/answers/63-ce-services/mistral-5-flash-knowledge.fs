module Solution

open Given

type ServiceEntry =
    | SetImage of string
    | AddPort of int
    | SetEnvironment of string * string

type DeploymentEntry =
    | SetRegion of string
    | AddService of Service

let image (value: string) : ServiceEntry = SetImage value
let port (value: int) : ServiceEntry = AddPort value
let env (key: string) (value: string) : ServiceEntry = SetEnvironment(key, value)
let region (value: string) : DeploymentEntry = SetRegion value

type ServiceBuilder(name: string) =
    member _.Yield(entry: ServiceEntry) : ServiceEntry list =
        [ entry ]

    member _.YieldFrom(entries: ServiceEntry list) : ServiceEntry list =
        entries

    member _.Zero() : ServiceEntry list =
        []

    member _.Combine(first: ServiceEntry list, second: ServiceEntry list) : ServiceEntry list =
        first @ second

    member _.Delay(f: unit -> ServiceEntry list) : ServiceEntry list =
        f ()

    member _.Run(entries: ServiceEntry list) : Service =
        let folder (currentImage, currentPorts, currentEnvironment) entry =
            match entry with
            | SetImage value ->
                (value, currentPorts, currentEnvironment)
            | AddPort value ->
                (currentImage, value :: currentPorts, currentEnvironment)
            | SetEnvironment (key, value) ->
                (currentImage, currentPorts, Map.add key value currentEnvironment)

        let (imageValue, portsReversed, environment) =
            List.fold
                folder
                (name, ([]: int list), Map.empty<string, string>)
                entries

        { Name = name
          Image = imageValue
          Ports = List.rev portsReversed
          Environment = environment }

    member _.For<'T>(sequence: seq<'T>, body: 'T -> ServiceEntry list) : ServiceEntry list =
        sequence |> Seq.toList |> List.collect body

let service (name: string) : ServiceBuilder =
    ServiceBuilder(name)

type DeploymentBuilder(name: string) =
    member _.Yield(entry: DeploymentEntry) : DeploymentEntry list =
        [ entry ]

    member _.Yield(value: Service) : DeploymentEntry list =
        [ AddService value ]

    member _.YieldFrom(services: Service list) : DeploymentEntry list =
        services |> List.map (fun value -> AddService value)

    member _.Zero() : DeploymentEntry list =
        []

    member _.Combine(first: DeploymentEntry list, second: DeploymentEntry list) : DeploymentEntry list =
        first @ second

    member _.Delay(f: unit -> DeploymentEntry list) : DeploymentEntry list =
        f ()

    member _.Run(entries: DeploymentEntry list) : Deployment =
        let folder (currentRegion, currentServices) entry =
            match entry with
            | SetRegion value ->
                (value, currentServices)
            | AddService value ->
                (currentRegion, value :: currentServices)

        let (regionValue, servicesReversed) =
            List.fold folder ("eu", ([]: Service list)) entries

        { Name = name
          Region = regionValue
          Services = List.rev servicesReversed }

    member _.For<'T>(sequence: seq<'T>, body: 'T -> DeploymentEntry list) : DeploymentEntry list =
        sequence |> Seq.toList |> List.collect body

let deployment (name: string) : DeploymentBuilder =
    DeploymentBuilder(name)
