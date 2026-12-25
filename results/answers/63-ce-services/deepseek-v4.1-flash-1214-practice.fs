module Solution

open Given

type ServiceEntry =
    | Image of string
    | Port of int
    | Env of string * string

type DeploymentEntry =
    | Region of string
    | ServiceEntry of Service

let image (img: string) : ServiceEntry = Image img
let port (p: int) : ServiceEntry = Port p
let env (k: string) (v: string) : ServiceEntry = Env (k, v)
let region (r: string) : DeploymentEntry = Region r

let private buildService (name: string) (entries: ServiceEntry list) : Service =
    let mutable image = name
    let ports = ResizeArray<int>()
    let env = ResizeArray<string * string>()
    for e in entries do
        match e with
        | Image img -> image <- img
        | Port p -> ports.Add p
        | Env (k, v) -> env.Add (k, v)
    { Name = name
      Image = image
      Ports = List.ofSeq ports
      Environment = env |> Seq.fold (fun m (k, v) -> Map.add k v m) Map.empty }

let private buildDeployment (name: string) (entries: DeploymentEntry list) : Deployment =
    let mutable region = "eu"
    let services = ResizeArray<Service>()
    for e in entries do
        match e with
        | Region r -> region <- r
        | ServiceEntry s -> services.Add s
    { Name = name
      Region = region
      Services = List.ofSeq services }

type ServiceBuilder(name: string) =
    member _.Yield(entry: ServiceEntry) = [entry]
    member _.YieldFrom(entries: ServiceEntry list) = entries
    member _.Zero() = []
    member _.Delay(body: unit -> ServiceEntry list) = body
    member _.Run(body: unit -> ServiceEntry list) = buildService name (body ())
    member _.Combine(first: ServiceEntry list, rest: unit -> ServiceEntry list) = first @ rest ()
    member _.For(items: seq<'a>, body: 'a -> ServiceEntry list) = items |> Seq.collect body |> List.ofSeq
    member _.While(cond: unit -> bool, body: unit -> ServiceEntry list) =
        let acc = ResizeArray<ServiceEntry>()
        while cond () do
            acc.AddRange(body ())
        List.ofSeq acc
    member _.TryWith(body: unit -> ServiceEntry list, handler: exn -> ServiceEntry list) =
        try body () with e -> handler e
    member _.TryFinally(body: unit -> ServiceEntry list, cleanup: unit -> unit) =
        try body () finally cleanup ()
    member _.Using(resource: 'r, body: 'r -> ServiceEntry list) : ServiceEntry list when 'r :> System.IDisposable =
        try body resource finally (resource :> System.IDisposable).Dispose()

type DeploymentBuilder(name: string) =
    member _.Yield(entry: DeploymentEntry) = [entry]
    member _.Yield(service: Service) = [ServiceEntry service]
    member _.YieldFrom(services: Service list) = services |> List.map ServiceEntry
    member _.Zero() = []
    member _.Delay(body: unit -> DeploymentEntry list) = body
    member _.Run(body: unit -> DeploymentEntry list) = buildDeployment name (body ())
    member _.Combine(first: DeploymentEntry list, rest: unit -> DeploymentEntry list) = first @ rest ()
    member _.For(items: seq<'a>, body: 'a -> DeploymentEntry list) = items |> Seq.collect body |> List.ofSeq
    member _.While(cond: unit -> bool, body: unit -> DeploymentEntry list) =
        let acc = ResizeArray<DeploymentEntry>()
        while cond () do
            acc.AddRange(body ())
        List.ofSeq acc
    member _.TryWith(body: unit -> DeploymentEntry list, handler: exn -> DeploymentEntry list) =
        try body () with e -> handler e
    member _.TryFinally(body: unit -> DeploymentEntry list, cleanup: unit -> unit) =
        try body () finally cleanup ()
    member _.Using(resource: 'r, body: 'r -> DeploymentEntry list) : DeploymentEntry list when 'r :> System.IDisposable =
        try body resource finally (resource :> System.IDisposable).Dispose()

let service (name: string) = ServiceBuilder(name)
let deployment (name: string) = DeploymentBuilder(name)
