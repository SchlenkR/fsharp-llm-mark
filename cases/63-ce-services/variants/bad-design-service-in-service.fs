module Solution

open Given

type ServiceEntry =
    | Image of string
    | Port of int
    | Env of key: string * value: string
    | Nested of Service

type DeploymentEntry =
    | Region of string
    | Include of Service

let image name = Image name
let port number = Port number
let env key value = Env(key, value)
let region name = Region name

let private addToService (service: Service) entry =
    match entry with
    | Image name -> { service with Image = name }
    | Port number -> { service with Ports = service.Ports @ [number] }
    | Env(key, value) -> { service with Environment = Map.add key value service.Environment }
    | Nested _ -> service

let private addToDeployment deployment entry =
    match entry with
    | Region name -> { deployment with Region = name }
    | Include service -> { deployment with Services = deployment.Services @ [service] }

type EntriesBuilder() =
    member _.Zero() = []
    member _.Delay(entries: unit -> 'entry list) = entries ()
    member _.Combine(first: 'entry list, rest: 'entry list) = first @ rest
    member _.For(items: 'item seq, body: 'item -> 'entry list) = items |> Seq.collect body |> List.ofSeq

type ServiceBuilder(name: string) =
    inherit EntriesBuilder()
    member _.Yield(entry: ServiceEntry) = [entry]
    member _.Yield(service: Service) = [Nested service]
    member _.YieldFrom(entries: ServiceEntry list) = entries

    member _.Run entries =
        ({ Name = name; Image = name; Ports = []; Environment = Map.empty }, entries)
        ||> List.fold addToService

type DeploymentBuilder(name: string) =
    inherit EntriesBuilder()
    member _.Yield(entry: DeploymentEntry) = [entry]
    member _.Yield(service: Service) = [Include service]
    member _.YieldFrom(services: Service list) = List.map Include services

    member _.Run entries =
        ({ Name = name; Region = "eu"; Services = [] }, entries)
        ||> List.fold addToDeployment

let service name = ServiceBuilder name
let deployment name = DeploymentBuilder name
