module Solution

open Given

type ServiceEntry =
    | Image of string
    | Port of int
    | EnvironmentVariable of string * string

type DeploymentEntry =
    | Region of string
    | DeploymentService of Service

let image value = Image value
let port value = Port value
let env key value = EnvironmentVariable(key, value)
let region value = Region value

type ServiceBuilder(name: string) =
    member _.Yield(entry: ServiceEntry) : ServiceEntry list = [entry]

    member _.YieldFrom(entries: seq<ServiceEntry>) : ServiceEntry list =
        List.ofSeq entries

    member _.Zero() : ServiceEntry list = []

    member _.Combine(first: ServiceEntry list, rest: unit -> ServiceEntry list) : ServiceEntry list =
        first @ rest ()

    member _.Delay(body: unit -> ServiceEntry list) : unit -> ServiceEntry list = body

    member _.For(items: seq<'a>, body: 'a -> ServiceEntry list) : ServiceEntry list =
        items |> Seq.collect body |> List.ofSeq

    member _.Run(body: unit -> ServiceEntry list) : Service =
        let image, ports, environment =
            body ()
            |> List.fold
                (fun (currentImage, currentPorts, currentEnvironment) entry ->
                    match entry with
                    | Image value -> value, currentPorts, currentEnvironment
                    | Port value -> currentImage, value :: currentPorts, currentEnvironment
                    | EnvironmentVariable(key, value) ->
                        currentImage, currentPorts, Map.add key value currentEnvironment)
                (name, [], Map.empty)

        { Name = name
          Image = image
          Ports = List.rev ports
          Environment = environment }

type DeploymentBuilder(name: string) =
    member _.Yield(entry: DeploymentEntry) : DeploymentEntry list = [entry]

    member _.Yield(service: Service) : DeploymentEntry list = [DeploymentService service]

    member _.YieldFrom(services: seq<Service>) : DeploymentEntry list =
        services |> Seq.map DeploymentService |> List.ofSeq

    member _.Zero() : DeploymentEntry list = []

    member _.Combine(first: DeploymentEntry list, rest: unit -> DeploymentEntry list) : DeploymentEntry list =
        first @ rest ()

    member _.Delay(body: unit -> DeploymentEntry list) : unit -> DeploymentEntry list = body

    member _.For(items: seq<'a>, body: 'a -> DeploymentEntry list) : DeploymentEntry list =
        items |> Seq.collect body |> List.ofSeq

    member _.Run(body: unit -> DeploymentEntry list) : Deployment =
        let region, services =
            body ()
            |> List.fold
                (fun (currentRegion, currentServices) entry ->
                    match entry with
                    | Region value -> value, currentServices
                    | DeploymentService service -> currentRegion, service :: currentServices)
                ("eu", [])

        { Name = name
          Region = region
          Services = List.rev services }

let service name = ServiceBuilder(name)
let deployment name = DeploymentBuilder(name)
