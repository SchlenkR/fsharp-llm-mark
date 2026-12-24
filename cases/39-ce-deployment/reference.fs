module Solution

open Given

type ServiceEntry = private ServiceEntry of (Service -> Service)
type DeploymentEntry = private DeploymentEntry of (Deployment -> Deployment)

let image name = ServiceEntry (fun service -> { service with Image = name })
let port number = ServiceEntry (fun service -> { service with Ports = service.Ports @ [number] })
let env key value = ServiceEntry (fun service -> { service with Environment = Map.add key value service.Environment })
let region name = DeploymentEntry (fun deployment -> { deployment with Region = name })

type EntriesBuilder() =
    member _.Zero() = []
    member _.Delay(entries: unit -> 'entry list) = entries ()
    member _.Combine(first: 'entry list, second: 'entry list) = first @ second
    member _.For(items: 'item seq, body: 'item -> 'entry list) = items |> Seq.map body |> List.concat
    member _.YieldFrom(entries: 'entry list) = entries

type ServiceBuilder(name: string) =
    inherit EntriesBuilder()
    member _.Yield(entry: ServiceEntry) = [entry]

    member _.Run entries =
        ({ Name = name; Image = name; Ports = []; Environment = Map.empty }, entries)
        ||> List.fold (fun service (ServiceEntry change) -> change service)

type DeploymentBuilder(name: string) =
    inherit EntriesBuilder()
    member _.Yield(entry: DeploymentEntry) = [entry]

    member _.Yield(service: Service) =
        [DeploymentEntry (fun deployment -> { deployment with Services = deployment.Services @ [service] })]

    member _.YieldFrom(services: Service list) =
        [DeploymentEntry (fun deployment -> { deployment with Services = deployment.Services @ services })]

    member _.Run entries =
        ({ Name = name; Region = "eu"; Services = [] }, entries)
        ||> List.fold (fun deployment (DeploymentEntry change) -> change deployment)

let service name = ServiceBuilder name
let deployment name = DeploymentBuilder name
