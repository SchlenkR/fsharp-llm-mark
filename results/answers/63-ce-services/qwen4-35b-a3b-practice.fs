module Solution

open Given

/// One line of a service block: an image, a port or an environment variable.
type ServiceEntry =
    | Image of string
    | Port of int
    | Env of string * string

/// One line of a deployment block: a region or a finished service.
type DeploymentEntry =
    | Region of string
    | AddService of Service

/// Sets the image of the service. If it appears several times, the last one counts.
let image (value: string) : ServiceEntry = Image value

/// Adds a port to the service. Ports keep their order, duplicates included.
let port (value: int) : ServiceEntry = Port value

/// Sets an environment variable of the service. If a key appears several times, the last value counts.
let env (key: string) (value: string) : ServiceEntry = Env (key, value)

/// Sets the region of the deployment. If it appears several times, the last one counts.
let region (value: string) : DeploymentEntry = Region value

let private buildService (name: string) (entries: ServiceEntry list) : Service =
    let image =
        (name, entries)
        ||> List.fold
            (fun current entry ->
                match entry with
                | Image value -> value
                | _ -> current)

    let ports =
        entries
        |> List.collect
            (fun entry ->
                match entry with
                | Port value -> [ value ]
                | _ -> [])

    let environment =
        entries
        |> List.fold
            (fun (map: Map<string, string>) entry ->
                match entry with
                | Env (key, value) -> Map.add key value map
                | _ -> map)
            Map.empty

    { Name = name; Image = image; Ports = ports; Environment = environment }

let private buildDeployment (name: string) (entries: DeploymentEntry list) : Deployment =
    let region =
        ("eu", entries)
        ||> List.fold
            (fun current entry ->
                match entry with
                | Region value -> value
                | _ -> current)

    let services =
        entries
        |> List.collect
            (fun entry ->
                match entry with
                | AddService value -> [ value ]
                | _ -> [])

    { Name = name; Region = region; Services = services }

/// The builder behind `service "name" { ... }`.
///
/// The lines of the block are collected as `ServiceEntry` values and the result
/// is turned into a `Service`. The builder only remembers the name, so one
/// `service "name"` can start any number of independent blocks.
type ServiceBuilder(name: string) =
    member _.Yield(entry: ServiceEntry) = [ entry ]

    member _.YieldFrom(entries: seq<ServiceEntry>) = List.ofSeq entries

    member _.Zero() = []

    member _.Combine(first: ServiceEntry list, rest: unit -> ServiceEntry list) = first @ rest ()

    member _.Delay(body: unit -> ServiceEntry list) = body

    member _.Run(entries: unit -> ServiceEntry list) = buildService name (entries ())

    member _.For(items: seq<'a>, body: 'a -> ServiceEntry list) =
        items |> Seq.collect body |> List.ofSeq

    member _.While(condition: unit -> bool, body: unit -> ServiceEntry list) =
        let parts = ResizeArray<ServiceEntry list>()
        while condition () do
            parts.Add(body ())
        parts |> List.ofSeq |> List.collect id

/// The builder behind `deployment "name" { ... }`.
///
/// The lines of the block are collected as `DeploymentEntry` values and the
/// result is turned into a `Deployment`. A finished `Service` is accepted as a
/// line, so both a nested `service "name" { ... }` block and a stored service
/// fit.
type DeploymentBuilder(name: string) =
    member _.Yield(entry: DeploymentEntry) = [ entry ]

    member _.Yield(service: Service) = [ AddService service ]

    member _.YieldFrom(services: seq<Service>) =
        services |> Seq.toList |> List.map AddService

    member _.Zero() = []

    member _.Combine(first: DeploymentEntry list, rest: unit -> DeploymentEntry list) =
        first @ rest ()

    member _.Delay(body: unit -> DeploymentEntry list) = body

    member _.Run(entries: unit -> DeploymentEntry list) = buildDeployment name (entries ())

    member _.For(items: seq<'a>, body: 'a -> DeploymentEntry list) =
        items |> Seq.collect body |> List.ofSeq

    member _.While(condition: unit -> bool, body: unit -> DeploymentEntry list) =
        let parts = ResizeArray<DeploymentEntry list>()
        while condition () do
            parts.Add(body ())
        parts |> List.ofSeq |> List.collect id

/// Starts a service block. Inside it, `image`, `port` and `env` add lines and
/// `yield!` adds a list of those entries.
let service (name: string) = ServiceBuilder(name)

/// Starts a deployment block. Inside it, `region` and a finished `Service` add
/// lines and `yield!` adds a list of services.
let deployment (name: string) = DeploymentBuilder(name)

// ---------------- temporary verification ----------------
let private same label expected found =
    if expected <> found then
        failwith $"{label}: expected %A{expected}, but got %A{found}"

let private svc name image ports variables =
    { Name = name; Image = image; Ports = ports; Environment = Map variables }

do
    // lines before and after a loop
    same
        "around loop"
        (svc "a" "a" [ 0; 1; 2; 3; 9 ] [])
        (service "a" {
            port 0
            for number in 1..3 do
                port number
            port 9
        })

    // a large loop, to check the stack in a Debug build
    let big =
        service "a" {
            for number in 1..100000 do
                port number
        }

    same "big loop count" 100000 big.Ports.Length
    same "big loop first" 1 big.Ports.[0]
    same "big loop last" 100000 big.Ports.[99999]

    // a large deployment loop
    let bigDep =
        deployment "d" {
            for number in 1..10000 do
                service $"s{number}" { port number }
        }

    same "big deployment count" 10000 bigDep.Services.Length
