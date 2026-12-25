module Solution

open Given

type ServiceEntry =
    private
    | SetImage of string
    | AddPort of int
    | SetEnv of string * string

type DeploymentEntry =
    private
    | SetRegion of string
    | AddService of Service

let image (value: string) : ServiceEntry = SetImage value
let port (value: int) : ServiceEntry = AddPort value
let env (key: string) (value: string) : ServiceEntry = SetEnv (key, value)
let region (value: string) : DeploymentEntry = SetRegion value

type ServiceBuilder(name: string) =
    member _.Yield(entry: ServiceEntry) : ServiceEntry list = [ entry ]

    member _.YieldFrom(entries: seq<ServiceEntry>) : ServiceEntry list =
        List.ofSeq entries

    member _.Zero() : ServiceEntry list = []

    member _.Delay(body: unit -> ServiceEntry list) : unit -> ServiceEntry list =
        body

    member _.Combine(first: ServiceEntry list, rest: unit -> ServiceEntry list) : ServiceEntry list =
        first @ rest ()

    member _.For(items: seq<'a>, body: 'a -> ServiceEntry list) : ServiceEntry list =
        let parts = ResizeArray<ServiceEntry>()

        for item in items do
            parts.AddRange(body item)

        List.ofSeq parts

    member _.While(condition: unit -> bool, body: unit -> ServiceEntry list) : ServiceEntry list =
        let parts = ResizeArray<ServiceEntry>()

        while condition () do
            parts.AddRange(body ())

        List.ofSeq parts

    member _.TryWith(body: unit -> ServiceEntry list, handler: exn -> ServiceEntry list) : ServiceEntry list =
        try body () with error -> handler error

    member _.TryFinally(body: unit -> ServiceEntry list, cleanup: unit -> unit) : ServiceEntry list =
        try body () finally cleanup ()

    member _.Using(resource: 'r, body: 'r -> ServiceEntry list) : ServiceEntry list =
        use _ = resource :> System.IDisposable
        body resource

    member _.Run(body: unit -> ServiceEntry list) : Service =
        let mutable imageValue = name
        let mutable ports = []
        let mutable environment : Map<string, string> = Map.empty

        for entry in body () do
            match entry with
            | SetImage value -> imageValue <- value
            | AddPort value -> ports <- value :: ports
            | SetEnv (key, value) -> environment <- Map.add key value environment

        { Name = name
          Image = imageValue
          Ports = List.rev ports
          Environment = environment }

type DeploymentBuilder(name: string) =
    member _.Yield(entry: DeploymentEntry) : DeploymentEntry list = [ entry ]

    member _.Yield(service: Service) : DeploymentEntry list =
        [ AddService service ]

    member _.YieldFrom(services: seq<Service>) : DeploymentEntry list =
        services |> Seq.map AddService |> List.ofSeq

    member _.Zero() : DeploymentEntry list = []

    member _.Delay(body: unit -> DeploymentEntry list) : unit -> DeploymentEntry list =
        body

    member _.Combine(first: DeploymentEntry list, rest: unit -> DeploymentEntry list) : DeploymentEntry list =
        first @ rest ()

    member _.For(items: seq<'a>, body: 'a -> DeploymentEntry list) : DeploymentEntry list =
        let parts = ResizeArray<DeploymentEntry>()

        for item in items do
            parts.AddRange(body item)

        List.ofSeq parts

    member _.While(condition: unit -> bool, body: unit -> DeploymentEntry list) : DeploymentEntry list =
        let parts = ResizeArray<DeploymentEntry>()

        while condition () do
            parts.AddRange(body ())

        List.ofSeq parts

    member _.TryWith(body: unit -> DeploymentEntry list, handler: exn -> DeploymentEntry list) : DeploymentEntry list =
        try body () with error -> handler error

    member _.TryFinally(body: unit -> DeploymentEntry list, cleanup: unit -> unit) : DeploymentEntry list =
        try body () finally cleanup ()

    member _.Using(resource: 'r, body: 'r -> DeploymentEntry list) : DeploymentEntry list =
        use _ = resource :> System.IDisposable
        body resource

    member _.Run(body: unit -> DeploymentEntry list) : Deployment =
        let mutable regionValue = "eu"
        let mutable services = []

        for entry in body () do
            match entry with
            | SetRegion value -> regionValue <- value
            | AddService service -> services <- service :: services

        { Name = name
          Region = regionValue
          Services = List.rev services }

let service (name: string) = ServiceBuilder name
let deployment (name: string) = DeploymentBuilder name
