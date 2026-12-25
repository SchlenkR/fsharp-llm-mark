module Solution

open Given

type ServiceEntry =
    | Image of string
    | Port of int
    | Env of string * string

type DeploymentEntry =
    | Region of string

type ServiceAccum = {
    Image: string option
    Ports: int list
    Environment: Map<string, string>
}

type DeploymentAccum = {
    Region: string option
    Services: Service list
}

let private emptyServiceAccum: ServiceAccum =
    { Image = None; Ports = []; Environment = Map.empty }

let private emptyDeploymentAccum: DeploymentAccum =
    { Region = None; Services = [] }

let private mergeEnv
    (first: Map<string, string>)
    (second: Map<string, string>)
    : Map<string, string> =
    Map.fold (fun acc key value -> Map.add key value acc) first second

let private mergeServiceAccum
    (first: ServiceAccum)
    (second: ServiceAccum)
    : ServiceAccum =
    { Image =
        match second.Image with
        | Some _ -> second.Image
        | None -> first.Image
      Ports = first.Ports @ second.Ports
      Environment = mergeEnv first.Environment second.Environment }

let private mergeDeploymentAccum
    (first: DeploymentAccum)
    (second: DeploymentAccum)
    : DeploymentAccum =
    { Region =
        match second.Region with
        | Some _ -> second.Region
        | None -> first.Region
      Services = first.Services @ second.Services }

type ServiceBuilder(name: string) =
    member _.Yield(entry: ServiceEntry) : ServiceAccum =
        match entry with
        | Image value ->
            { Image = Some value; Ports = []; Environment = Map.empty }
        | Port value ->
            { Image = None; Ports = [ value ]; Environment = Map.empty }
        | Env (key, value) ->
            { Image = None; Ports = []; Environment = Map.add key value Map.empty }

    member _.Zero() : ServiceAccum = emptyServiceAccum

    member _.Delay(body: unit -> ServiceAccum) : unit -> ServiceAccum = body

    member _.Run(body: unit -> ServiceAccum) : Service =
        let accum = body ()
        { Name = name
          Image = accum.Image |> Option.defaultValue name
          Ports = accum.Ports
          Environment = accum.Environment }

    member _.Combine(first: ServiceAccum, rest: unit -> ServiceAccum) : ServiceAccum =
        mergeServiceAccum first (rest ())

    member _.YieldFrom(entries: seq<ServiceEntry>) : ServiceAccum =
        let mutable image: string option = None
        let ports = ResizeArray<int>()
        let mutable envMap: Map<string, string> = Map.empty
        for entry in entries do
            match entry with
            | Image value -> image <- Some value
            | Port value -> ports.Add value
            | Env (key, value) -> envMap <- Map.add key value envMap
        { Image = image; Ports = List.ofSeq ports; Environment = envMap }

    member _.For(items: seq<'a>, body: 'a -> ServiceAccum) : ServiceAccum =
        let mutable image: string option = None
        let ports = ResizeArray<int>()
        let mutable envMap: Map<string, string> = Map.empty
        for item in items do
            let part = body item
            match part.Image with
            | Some value -> image <- Some value
            | None -> ()
            for p in part.Ports do
                ports.Add p
            envMap <- mergeEnv envMap part.Environment
        { Image = image; Ports = List.ofSeq ports; Environment = envMap }

    member _.While(condition: unit -> bool, body: unit -> ServiceAccum) : ServiceAccum =
        let mutable image: string option = None
        let ports = ResizeArray<int>()
        let mutable envMap: Map<string, string> = Map.empty
        while condition () do
            let part = body ()
            match part.Image with
            | Some value -> image <- Some value
            | None -> ()
            for p in part.Ports do
                ports.Add p
            envMap <- mergeEnv envMap part.Environment
        { Image = image; Ports = List.ofSeq ports; Environment = envMap }

    member _.TryWith(body: unit -> ServiceAccum, handler: exn -> ServiceAccum) : ServiceAccum =
        try
            body ()
        with error ->
            handler error

    member _.TryFinally(body: unit -> ServiceAccum, compensation: unit -> unit) : ServiceAccum =
        try
            body ()
        finally
            compensation ()

    member _.Using(resource: 'r, body: 'r -> ServiceAccum) : ServiceAccum when 'r :> System.IDisposable =
        use _ = resource :> System.IDisposable
        body resource

type DeploymentBuilder(name: string) =
    member _.Yield(service: Service) : DeploymentAccum =
        { Region = None; Services = [ service ] }

    member _.Yield(entry: DeploymentEntry) : DeploymentAccum =
        match entry with
        | Region value -> { Region = Some value; Services = [] }

    member _.Zero() : DeploymentAccum = emptyDeploymentAccum

    member _.Delay(body: unit -> DeploymentAccum) : unit -> DeploymentAccum = body

    member _.Run(body: unit -> DeploymentAccum) : Deployment =
        let accum = body ()
        { Name = name
          Region = accum.Region |> Option.defaultValue "eu"
          Services = accum.Services }

    member _.Combine(first: DeploymentAccum, rest: unit -> DeploymentAccum) : DeploymentAccum =
        mergeDeploymentAccum first (rest ())

    member _.YieldFrom(services: seq<Service>) : DeploymentAccum =
        { Region = None; Services = List.ofSeq services }

    member _.For(items: seq<'a>, body: 'a -> DeploymentAccum) : DeploymentAccum =
        let mutable region: string option = None
        let services = ResizeArray<Service>()
        for item in items do
            let part = body item
            match part.Region with
            | Some value -> region <- Some value
            | None -> ()
            for s in part.Services do
                services.Add s
        { Region = region; Services = List.ofSeq services }

    member _.While(condition: unit -> bool, body: unit -> DeploymentAccum) : DeploymentAccum =
        let mutable region: string option = None
        let services = ResizeArray<Service>()
        while condition () do
            let part = body ()
            match part.Region with
            | Some value -> region <- Some value
            | None -> ()
            for s in part.Services do
                services.Add s
        { Region = region; Services = List.ofSeq services }

    member _.TryWith(body: unit -> DeploymentAccum, handler: exn -> DeploymentAccum) : DeploymentAccum =
        try
            body ()
        with error ->
            handler error

    member _.TryFinally(body: unit -> DeploymentAccum, compensation: unit -> unit) : DeploymentAccum =
        try
            body ()
        finally
            compensation ()

    member _.Using(resource: 'r, body: 'r -> DeploymentAccum) : DeploymentAccum when 'r :> System.IDisposable =
        use _ = resource :> System.IDisposable
        body resource

let image (value: string) : ServiceEntry = Image value

let port (value: int) : ServiceEntry = Port value

let env (key: string) (value: string) : ServiceEntry = Env (key, value)

let region (value: string) : DeploymentEntry = Region value

let service (name: string) : ServiceBuilder = ServiceBuilder(name)

let deployment (name: string) : DeploymentBuilder = DeploymentBuilder(name)
