module Solution

open Given

/// An entry produced by region, image, port or env, or a finished Service
/// (converted implicitly so that mixed lists can be spliced with yield!).
type Entry =
    | ERegion of string
    | EImage of string
    | EPort of int
    | EEnv of string * string
    | EService of Service

    static member op_Implicit(service: Service) : Entry = EService service

let region (value: string) : Entry = ERegion value
let image (value: string) : Entry = EImage value
let port (value: int) : Entry = EPort value
let env (key: string) (value: string) : Entry = EEnv (key, value)

module private Build =
    let toEntries (items: seq<'a>) : Entry list =
        items
        |> Seq.map (fun item ->
            match box item with
            | :? Entry as entry -> entry
            | :? Service as svc -> EService svc
            | other -> failwithf "Unknown entry: %A" other)
        |> List.ofSeq

    let service (name: string) (entries: Entry list) : Service =
        let mutable img = name
        let mutable portsRev = []
        let mutable variables = Map.empty
        for entry in entries do
            match entry with
            | EImage value -> img <- value
            | EPort value -> portsRev <- value :: portsRev
            | EEnv (key, value) -> variables <- Map.add key value variables
            | ERegion _ | EService _ -> ()
        { Name = name; Image = img; Ports = List.rev portsRev; Environment = variables }

    let deployment (name: string) (entries: Entry list) : Deployment =
        let mutable reg = "eu"
        let mutable servicesRev = []
        for entry in entries do
            match entry with
            | ERegion value -> reg <- value
            | EService svc -> servicesRev <- svc :: servicesRev
            | EImage _ | EPort _ | EEnv _ -> ()
        { Name = name; Region = reg; Services = List.rev servicesRev }

type ServiceBuilder(name: string) =
    member _.Yield(entry: Entry) : Entry list = [ entry ]
    member _.Yield(_service: Service) : Entry list = []
    member _.YieldFrom(items: seq<'a>) : Entry list = Build.toEntries items
    member _.Zero() : Entry list = []
    member _.Combine(first: Entry list, rest: Entry list) : Entry list = first @ rest
    member _.Delay(body: unit -> Entry list) : Entry list = body ()
    member _.For(items: seq<'a>, body: 'a -> Entry list) : Entry list =
        items |> Seq.collect body |> List.ofSeq
    member _.Run(entries: Entry list) : Service = Build.service name entries

type DeploymentBuilder(name: string) =
    member _.Yield(entry: Entry) : Entry list = [ entry ]
    member _.Yield(service: Service) : Entry list = [ EService service ]
    member _.YieldFrom(items: seq<'a>) : Entry list = Build.toEntries items
    member _.Zero() : Entry list = []
    member _.Combine(first: Entry list, rest: Entry list) : Entry list = first @ rest
    member _.Delay(body: unit -> Entry list) : Entry list = body ()
    member _.For(items: seq<'a>, body: 'a -> Entry list) : Entry list =
        items |> Seq.collect body |> List.ofSeq
    member _.Run(entries: Entry list) : Deployment = Build.deployment name entries

let service (name: string) = ServiceBuilder(name)
let deployment (name: string) = DeploymentBuilder(name)
