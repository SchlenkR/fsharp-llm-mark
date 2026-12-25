module Solution

open Given

type ServiceEntry =
    | ImageEntry of string
    | PortEntry of int
    | EnvEntry of string * string

type DeploymentEntry =
    | RegionEntry of string
    | ServicePart of Service

type ServiceBuilder(name: string) =
    member _.Yield(entry: ServiceEntry) = Seq.singleton entry
    member _.YieldFrom(entries: ServiceEntry seq) = entries
    member _.Zero() : ServiceEntry seq = Seq.empty
    member _.Delay(body: unit -> ServiceEntry seq) = body
    member _.Combine(first: ServiceEntry seq, rest: unit -> ServiceEntry seq) = Seq.append first (rest ())
    member _.For(items: 'item seq, body: 'item -> ServiceEntry seq) = Seq.collect body items

    member _.Run(body: unit -> ServiceEntry seq) : Service =
        let entries = List.ofSeq (body ())

        { Name = name
          Image = entries |> List.choose (function ImageEntry image -> Some image | _ -> None) |> List.tryLast |> Option.defaultValue name
          Ports = entries |> List.choose (function PortEntry port -> Some port | _ -> None)
          Environment = entries |> List.choose (function EnvEntry(key, value) -> Some(key, value) | _ -> None) |> Map.ofList }

type DeploymentBuilder(name: string) =
    member _.Yield(entry: DeploymentEntry) = Seq.singleton entry
    member _.Yield(service: Service) = Seq.singleton (ServicePart service)
    member _.YieldFrom(services: Service seq) = Seq.map ServicePart services
    member _.Zero() : DeploymentEntry seq = Seq.empty
    member _.Delay(body: unit -> DeploymentEntry seq) = body
    member _.Combine(first: DeploymentEntry seq, rest: unit -> DeploymentEntry seq) = Seq.append first (rest ())
    member _.For(items: 'item seq, body: 'item -> DeploymentEntry seq) = Seq.collect body items

    member _.Run(body: unit -> DeploymentEntry seq) : Deployment =
        let entries = List.ofSeq (body ())

        { Name = name
          Region = entries |> List.choose (function RegionEntry region -> Some region | _ -> None) |> List.tryLast |> Option.defaultValue "eu"
          Services = entries |> List.choose (function ServicePart service -> Some service | _ -> None) }

let image name = ImageEntry name
let port number = PortEntry number
let env key value = EnvEntry(key, value)
let region name = RegionEntry name
let service name = ServiceBuilder name
let deployment name = DeploymentBuilder name
