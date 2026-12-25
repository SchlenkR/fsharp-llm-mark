module Solution

open Given

/// An entry that can occur in a service block.
[<RequireQualifiedAccess>]
type ServiceEntry =
    | Image of string
    | Port of int
    | Environment of string * string

/// An entry that can occur directly in a deployment block.
[<RequireQualifiedAccess>]
type DeploymentEntry =
    | Region of string
    | Service of Service

let image value = ServiceEntry.Image value
let port value = ServiceEntry.Port value
let env key value = ServiceEntry.Environment(key, value)
let region value = DeploymentEntry.Region value

type ServiceBuilder(name: string) =
    member _.Yield(entry: ServiceEntry) : ServiceEntry list =
        [ entry ]

    member _.YieldFrom(entries: seq<ServiceEntry>) : ServiceEntry list =
        List.ofSeq entries

    member _.Zero() : ServiceEntry list =
        []

    member _.Delay(body: unit -> ServiceEntry list) : ServiceEntry list =
        body ()

    member _.Combine(first: ServiceEntry list, rest: ServiceEntry list) : ServiceEntry list =
        first @ rest

    member _.For(items: seq<'a>, body: 'a -> ServiceEntry list) : ServiceEntry list =
        items |> Seq.collect body |> List.ofSeq

    member _.Run(entries: ServiceEntry list) : Service =
        let image, ports, environment =
            entries
            |> List.fold
                (fun (currentImage, currentPorts, currentEnvironment) entry ->
                    match entry with
                    | ServiceEntry.Image value ->
                        Some value, currentPorts, currentEnvironment
                    | ServiceEntry.Port value ->
                        currentImage, value :: currentPorts, currentEnvironment
                    | ServiceEntry.Environment(key, value) ->
                        currentImage, currentPorts, Map.add key value currentEnvironment)
                (None, [], Map.empty)

        { Name = name
          Image = defaultArg image name
          Ports = List.rev ports
          Environment = environment }

type DeploymentBuilder(name: string) =
    member _.Yield(entry: DeploymentEntry) : DeploymentEntry list =
        [ entry ]

    member _.Yield(service: Service) : DeploymentEntry list =
        [ DeploymentEntry.Service service ]

    member _.YieldFrom(services: seq<Service>) : DeploymentEntry list =
        services |> Seq.map DeploymentEntry.Service |> List.ofSeq

    member _.Zero() : DeploymentEntry list =
        []

    member _.Delay(body: unit -> DeploymentEntry list) : DeploymentEntry list =
        body ()

    member _.Combine(first: DeploymentEntry list, rest: DeploymentEntry list) : DeploymentEntry list =
        first @ rest

    member _.For(items: seq<'a>, body: 'a -> DeploymentEntry list) : DeploymentEntry list =
        items |> Seq.collect body |> List.ofSeq

    member _.Run(entries: DeploymentEntry list) : Deployment =
        let region, services =
            entries
            |> List.fold
                (fun (currentRegion, currentServices) entry ->
                    match entry with
                    | DeploymentEntry.Region value ->
                        Some value, currentServices
                    | DeploymentEntry.Service service ->
                        currentRegion, service :: currentServices)
                (None, [])

        { Name = name
          Region = defaultArg region "eu"
          Services = List.rev services }

let service name = ServiceBuilder(name)
let deployment name = DeploymentBuilder(name)
