module Solution

open Given

/// One line of a service block: an image, a port or an environment variable.
type ServiceEntry =
    | SetImage of string
    | AddPort of int
    | SetEnv of string * string

/// One line of a deployment block: a region or a finished service.
type DeployEntry =
    | SetRegion of string
    | AddService of Service

/// Builder behind `service "name" { ... }`. It collects the entries of one block.
type ServiceBuilder(name: string) =

    member _.Yield(entry: ServiceEntry) : ServiceEntry list = [ entry ]

    member _.YieldFrom(entries: seq<ServiceEntry>) : ServiceEntry list = List.ofSeq entries

    member _.Zero() : ServiceEntry list = []

    member _.Delay(body: unit -> ServiceEntry list) : unit -> ServiceEntry list = body

    member _.Combine(first: ServiceEntry list, rest: unit -> ServiceEntry list) : ServiceEntry list =
        first @ rest ()

    member _.For(items: seq<'T>, body: 'T -> ServiceEntry list) : ServiceEntry list =
        items |> Seq.collect body |> List.ofSeq

    member _.While(condition: unit -> bool, body: unit -> ServiceEntry list) : ServiceEntry list =
        let mutable collected = []
        while condition () do
            collected <- collected @ body ()
        collected

    member _.TryWith(body: unit -> ServiceEntry list, handler: exn -> ServiceEntry list) : ServiceEntry list =
        try body () with error -> handler error

    member _.TryFinally(body: unit -> ServiceEntry list, compensation: unit -> unit) : ServiceEntry list =
        try body () finally compensation ()

    member _.Using(resource: 'T, body: 'T -> ServiceEntry list) : ServiceEntry list when 'T :> System.IDisposable =
        try body resource finally resource.Dispose()

    member _.Run(entries: unit -> ServiceEntry list) : Service =
        let mutable image = name
        let mutable ports = []
        let mutable environment = Map.empty<string, string>

        for entry in entries () do
            match entry with
            | SetImage value -> image <- value
            | AddPort number -> ports <- number :: ports
            | SetEnv (key, value) -> environment <- Map.add key value environment

        { Name = name
          Image = image
          Ports = List.rev ports
          Environment = environment }

/// Builder behind `deployment "name" { ... }`. It collects the entries of one block.
type DeployBuilder(name: string) =

    member _.Yield(entry: DeployEntry) : DeployEntry list = [ entry ]

    member _.Yield(item: Service) : DeployEntry list = [ AddService item ]

    member _.YieldFrom(services: seq<Service>) : DeployEntry list =
        services |> Seq.map AddService |> List.ofSeq

    member _.Zero() : DeployEntry list = []

    member _.Delay(body: unit -> DeployEntry list) : unit -> DeployEntry list = body

    member _.Combine(first: DeployEntry list, rest: unit -> DeployEntry list) : DeployEntry list =
        first @ rest ()

    member _.For(items: seq<'T>, body: 'T -> DeployEntry list) : DeployEntry list =
        items |> Seq.collect body |> List.ofSeq

    member _.While(condition: unit -> bool, body: unit -> DeployEntry list) : DeployEntry list =
        let mutable collected = []
        while condition () do
            collected <- collected @ body ()
        collected

    member _.TryWith(body: unit -> DeployEntry list, handler: exn -> DeployEntry list) : DeployEntry list =
        try body () with error -> handler error

    member _.TryFinally(body: unit -> DeployEntry list, compensation: unit -> unit) : DeployEntry list =
        try body () finally compensation ()

    member _.Using(resource: 'T, body: 'T -> DeployEntry list) : DeployEntry list when 'T :> System.IDisposable =
        try body resource finally resource.Dispose()

    member _.Run(entries: unit -> DeployEntry list) : Deployment =
        let mutable region = "eu"
        let mutable services = []

        for entry in entries () do
            match entry with
            | SetRegion value -> region <- value
            | AddService item -> services <- item :: services

        { Name = name
          Region = region
          Services = List.rev services }

/// Opens a service block.
let service (name: string) : ServiceBuilder = ServiceBuilder name

/// Opens a deployment block.
let deployment (name: string) : DeployBuilder = DeployBuilder name

/// Sets the image of a service.
let image (value: string) : ServiceEntry = SetImage value

/// Adds a port to a service.
let port (number: int) : ServiceEntry = AddPort number

/// Sets an environment variable of a service.
let env (key: string) (value: string) : ServiceEntry = SetEnv (key, value)

/// Sets the region of a deployment.
let region (value: string) : DeployEntry = SetRegion value
