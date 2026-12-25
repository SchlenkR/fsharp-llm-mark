module Solution

open Given

type ServiceEntry =
    | Image of string
    | Port of int
    | Env of key: string * value: string

type DeploymentEntry =
    | Region of string
    | Include of Service

let image name = box (Image name)
let port number = box (Port number)
let env key value = box (Env(key, value))
let region name = box (Region name)

let private toServiceEntry (entry: obj) =
    match entry with
    | :? ServiceEntry as entry -> entry
    | _ -> invalidOp "Only image, port and env are allowed in a service"

let private toDeploymentEntry (entry: obj) =
    match entry with
    | :? DeploymentEntry as entry -> entry
    | :? Service as service -> Include service
    | _ -> invalidOp "Only region and services are allowed in a deployment"

let private addToService (service: Service) entry =
    match entry with
    | Image name -> { service with Image = name }
    | Port number -> { service with Ports = service.Ports @ [number] }
    | Env(key, value) -> { service with Environment = Map.add key value service.Environment }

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
    member _.Yield(entry: obj) = [toServiceEntry entry]
    member _.YieldFrom(entries: obj list) = List.map toServiceEntry entries

    member _.Run entries =
        ({ Name = name; Image = name; Ports = []; Environment = Map.empty }, entries)
        ||> List.fold addToService

type DeploymentBuilder(name: string) =
    inherit EntriesBuilder()
    member _.Yield(entry: obj) = [toDeploymentEntry entry]
    member _.YieldFrom(services: Service list) = List.map Include services

    member _.Run entries =
        ({ Name = name; Region = "eu"; Services = [] }, entries)
        ||> List.fold addToDeployment

let service name = ServiceBuilder name
let deployment name = DeploymentBuilder name
