module Solution

open Given

type Entry =
    | Region of string
    | Image of string
    | Port of int
    | Env of string * string
    | Part of Service

let region name = Region name
let image name = Image name
let port number = Port number
let env key value = Env(key, value)

type EntriesBuilder() =
    member _.Yield(entry: Entry) = [entry]
    member _.YieldFrom(entries: Entry list) = entries
    member _.Zero() : Entry list = []
    member _.Delay(entries: unit -> Entry list) = entries ()
    member _.Combine(first: Entry list, rest: Entry list) = first @ rest
    member _.For(items: 'item seq, body: 'item -> Entry list) = items |> Seq.collect body |> List.ofSeq

type ServiceBuilder(name: string) =
    inherit EntriesBuilder()

    member _.Run entries : Service =
        ({ Name = name; Image = name; Ports = []; Environment = Map.empty }, entries)
        ||> List.fold (fun service entry ->
            match entry with
            | Image name -> { service with Image = name }
            | Port number -> { service with Ports = service.Ports @ [number] }
            | Env(key, value) -> { service with Environment = Map.add key value service.Environment }
            | _ -> service)

type DeploymentBuilder(name: string) =
    inherit EntriesBuilder()
    member _.Yield(service: Service) = [Part service]
    member _.YieldFrom(services: Service list) = List.map Part services

    member _.Run entries : Deployment =
        ({ Name = name; Region = "eu"; Services = [] }, entries)
        ||> List.fold (fun deployment entry ->
            match entry with
            | Region name -> { deployment with Region = name }
            | Part service -> { deployment with Services = deployment.Services @ [service] }
            | _ -> deployment)

let service name = ServiceBuilder name
let deployment name = DeploymentBuilder name
