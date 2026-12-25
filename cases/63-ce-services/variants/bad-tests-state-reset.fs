module Solution

open Given

type ServiceEntry =
    | Image of string
    | Port of int
    | Env of string * string

type DeploymentEntry = Region of string

let image name = Image name
let port number = Port number
let env key value = Env(key, value)
let region name = Region name

type BlockBuilder() =
    member _.Zero() = ()
    member _.Delay(body: unit -> unit) = body
    member _.Combine(_: unit, rest: unit -> unit) = rest ()
    member _.For(items: 'item seq, body: 'item -> unit) = Seq.iter body items

type ServiceBuilder(name: string) =
    inherit BlockBuilder()
    let empty = { Name = name; Image = name; Ports = []; Environment = Map.empty }
    let mutable service = empty

    member _.Yield(entry: ServiceEntry) =
        match entry with
        | Image name -> service <- { service with Image = name }
        | Port number -> service <- { service with Ports = service.Ports @ [number] }
        | Env(key, value) -> service <- { service with Environment = Map.add key value service.Environment }

    member this.YieldFrom(entries: ServiceEntry list) = for entry in entries do this.Yield entry

    member _.Run(body: unit -> unit) =
        service <- empty
        body ()
        service

type DeploymentBuilder(name: string) =
    inherit BlockBuilder()
    let empty = { Name = name; Region = "eu"; Services = [] }
    let mutable deployment = empty

    member _.Yield(Region name: DeploymentEntry) = deployment <- { deployment with Region = name }
    member _.Yield(service: Service) = deployment <- { deployment with Services = deployment.Services @ [service] }
    member this.YieldFrom(services: Service list) = for service in services do this.Yield service

    member _.Run(body: unit -> unit) =
        deployment <- empty
        body ()
        deployment

let service name = ServiceBuilder name
let deployment name = DeploymentBuilder name
