module Solution

open Given

type Entry =
    | Region of string
    | Image of string
    | Port of int
    | Env of string * string
    | ServiceEntry of Service

let region value = Region value
let image value = Image value
let port value = Port value
let env key value = Env(key, value)

type ServiceBuilder(name: string) =
    member _.Yield(entry: Entry) = [ entry ]
    member _.YieldFrom(entries: seq<Entry>) = List.ofSeq entries
    member _.Zero() = []
    member _.Delay(body: unit -> Entry list) = body ()
    member _.Combine(first: Entry list, rest: Entry list) = first @ rest
    member _.For(items: seq<'a>, body: 'a -> Entry list) =
        items |> Seq.collect body |> List.ofSeq

    member _.Run(entries: Entry list) : Service =
        let mutable selectedImage = None
        let mutable ports = []
        let mutable variables = Map.empty

        for entry in entries do
            match entry with
            | Image value -> selectedImage <- Some value
            | Port value -> ports <- value :: ports
            | Env(key, value) -> variables <- Map.add key value variables
            | Region _ | ServiceEntry _ -> ()

        { Name = name
          Image = defaultArg selectedImage name
          Ports = List.rev ports
          Environment = variables }

type DeploymentBuilder(name: string) =
    member _.Yield(entry: Entry) = [ entry ]
    member _.Yield(service: Service) = [ ServiceEntry service ]
    member _.YieldFrom(entries: seq<Entry>) = List.ofSeq entries
    member _.YieldFrom(services: seq<Service>) =
        services |> Seq.map ServiceEntry |> List.ofSeq
    member _.Zero() = []
    member _.Delay(body: unit -> Entry list) = body ()
    member _.Combine(first: Entry list, rest: Entry list) = first @ rest
    member _.For(items: seq<'a>, body: 'a -> Entry list) =
        items |> Seq.collect body |> List.ofSeq

    member _.Run(entries: Entry list) : Deployment =
        let mutable selectedRegion = None
        let mutable services = []

        for entry in entries do
            match entry with
            | Region value -> selectedRegion <- Some value
            | ServiceEntry service -> services <- service :: services
            | Image _ | Port _ | Env _ -> ()

        { Name = name
          Region = defaultArg selectedRegion "eu"
          Services = List.rev services }

let service name = ServiceBuilder(name)
let deployment name = DeploymentBuilder(name)
