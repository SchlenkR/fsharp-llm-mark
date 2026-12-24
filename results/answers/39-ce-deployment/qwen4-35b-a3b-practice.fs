module Solution

open Given

/// One line inside a block.
type Entry =
    | Region of string
    | Image of string
    | Port of int
    | Env of string * string
    | ServiceEntry of Service

let region (value: string) = Region value
let image (value: string) = Image value
let port (value: int) = Port value
let env (key: string) (value: string) = Env(key, value)

type DeployState = { Region: string option; Services: Service list }

type ServiceState = { Image: string option; Ports: int list; Environment: Map<string, string> }

let private emptyDeploy : DeployState = { Region = None; Services = [] }
let private emptyService : ServiceState = { Image = None; Ports = []; Environment = Map.empty }

let private mergeEnvironment (left: Map<string, string>) (right: Map<string, string>) =
    Seq.fold
        (fun acc (kv: System.Collections.Generic.KeyValuePair<string, string>) -> Map.add kv.Key kv.Value acc)
        left
        right

let private applyEntry (entry: Entry) (state: ServiceState) =
    match entry with
    | Image value -> { state with Image = Some value }
    | Port value -> { state with Ports = state.Ports @ [ value ] }
    | Env(key, value) -> { state with Environment = Map.add key value state.Environment }
    | _ -> state

let private applyDeployEntry (entry: Entry) (state: DeployState) =
    match entry with
    | Region value -> { state with Region = Some value }
    | ServiceEntry service -> { state with Services = state.Services @ [ service ] }
    | _ -> state

type DeploymentBuilder(name: string) =
    member _.Yield(entry: Entry) : DeployState = applyDeployEntry entry emptyDeploy
    member _.Yield(service: Service) : DeployState = { emptyDeploy with Services = [ service ] }

    member _.YieldFrom(entries: seq<Entry>) : DeployState =
        Seq.fold (fun state entry -> applyDeployEntry entry state) emptyDeploy entries

    member _.YieldFrom(services: seq<Service>) : DeployState =
        Seq.fold (fun state service -> { state with Services = state.Services @ [ service ] }) emptyDeploy services

    member _.Zero() : DeployState = emptyDeploy

    member _.Combine(left: DeployState, right: DeployState) : DeployState =
        { Region =
            match right.Region with
            | Some value -> Some value
            | None -> left.Region
          Services = left.Services @ right.Services }

    member _.Delay(body: unit -> DeployState) : DeployState = body ()

    member this.For(items: seq<'T>, body: 'T -> DeployState) : DeployState =
        Seq.fold (fun state item -> this.Combine(state, body item)) (this.Zero()) items

    member _.Run(state: DeployState) : Deployment =
        { Name = name
          Region = defaultArg state.Region "eu"
          Services = state.Services }

type ServiceBuilder(name: string) =
    member _.Yield(entry: Entry) : ServiceState = applyEntry entry emptyService

    member _.YieldFrom(entries: seq<Entry>) : ServiceState =
        Seq.fold (fun state entry -> applyEntry entry state) emptyService entries

    member _.Zero() : ServiceState = emptyService

    member _.Combine(left: ServiceState, right: ServiceState) : ServiceState =
        { Image =
            match right.Image with
            | Some value -> Some value
            | None -> left.Image
          Ports = left.Ports @ right.Ports
          Environment = mergeEnvironment left.Environment right.Environment }

    member _.Delay(body: unit -> ServiceState) : ServiceState = body ()

    member this.For(items: seq<'T>, body: 'T -> ServiceState) : ServiceState =
        Seq.fold (fun state item -> this.Combine(state, body item)) (this.Zero()) items

    member _.Run(state: ServiceState) : Service =
        { Name = name
          Image = defaultArg state.Image name
          Ports = state.Ports
          Environment = state.Environment }

let deployment (name: string) = DeploymentBuilder(name)
let service (name: string) = ServiceBuilder(name)
