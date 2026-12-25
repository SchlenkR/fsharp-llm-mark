module Solution

open Given

type ServiceEntry =
    | Image of string
    | Port of int
    | Env of key: string * value: string

let image name = Image name
let port number = Port number
let env key value = Env(key, value)

type Region = Region of string

let region name = Region name

type ServiceBuilder(name: string) =
    let empty: Service = { Name = name; Image = name; Ports = []; Environment = Map.empty }

    let merge (first: Service) (rest: Service) =
        { first with
            Image = if rest.Image = name then first.Image else rest.Image
            Ports = first.Ports @ rest.Ports
            Environment = Map.fold (fun all key value -> Map.add key value all) first.Environment rest.Environment }

    let toService entry =
        match entry with
        | Image name -> { empty with Image = name }
        | Port number -> { empty with Ports = [number] }
        | Env(key, value) -> { empty with Environment = Map [key, value] }

    member _.Yield(entry: ServiceEntry) = toService entry
    member _.YieldFrom(entries: ServiceEntry list) = entries |> List.map toService |> List.fold merge empty
    member _.Zero() = empty
    member _.Delay(body: unit -> Service) = body ()
    member _.Combine(first: Service, rest: Service) = merge first rest
    member _.For(items: 'item seq, body: 'item -> Service) = items |> Seq.map body |> Seq.fold merge empty

type DeploymentBuilder(name: string) =
    let empty: Deployment = { Name = name; Region = "eu"; Services = [] }

    let merge (first: Deployment) (rest: Deployment) =
        { first with
            Region = if rest.Region = "eu" then first.Region else rest.Region
            Services = first.Services @ rest.Services }

    member _.Yield(Region name: Region) = { empty with Region = name }
    member _.Yield(service: Service) = { empty with Services = [service] }
    member _.YieldFrom(services: Service list) = { empty with Services = services }
    member _.Zero() = empty
    member _.Delay(body: unit -> Deployment) = body ()
    member _.Combine(first: Deployment, rest: Deployment) = merge first rest
    member _.For(items: 'item seq, body: 'item -> Deployment) = items |> Seq.map body |> Seq.fold merge empty

let service name = ServiceBuilder name
let deployment name = DeploymentBuilder name
