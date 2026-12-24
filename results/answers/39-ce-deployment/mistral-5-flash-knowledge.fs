module Solution

open Given

type Entry =
    | RegionEntry of string
    | ImageEntry of string
    | PortEntry of int
    | EnvEntry of string * string
    | ServiceEntry of Service

let region value = RegionEntry value
let image value = ImageEntry value
let port value = PortEntry value
let env key value = EnvEntry(key, value)

type DeploymentBuilder(name: string) =
    member _.Zero(): Entry list = []

    member _.Yield(entry: Entry): Entry list = [ entry ]

    member _.Yield(builtService: Service): Entry list =
        [ ServiceEntry builtService ]

    member _.YieldFrom(entries: seq<Entry>): Entry list =
        List.ofSeq entries

    member _.YieldFrom(builtServices: seq<Service>): Entry list =
        builtServices |> Seq.map ServiceEntry |> List.ofSeq

    member _.Combine(head: Entry list, tail: Entry list): Entry list =
        head @ tail

    member _.For(sequence: seq<'T>, body: 'T -> Entry list): Entry list =
        let entries = ResizeArray<Entry>()

        for item in sequence do
            entries.AddRange(body item)

        List.ofSeq entries

    member _.Run(entries: Entry list): Deployment =
        let mutable currentRegion = "eu"
        let mutable services = ([]: Service list)

        for entry in entries do
            match entry with
            | RegionEntry value -> currentRegion <- value
            | ServiceEntry value -> services <- value :: services
            | _ -> ()

        {
            Name = name
            Region = currentRegion
            Services = List.rev services
        }

type ServiceBuilder(name: string) =
    member _.Zero(): Entry list = []

    member _.Yield(entry: Entry): Entry list = [ entry ]

    member _.YieldFrom(entries: seq<Entry>): Entry list =
        List.ofSeq entries

    member _.Combine(head: Entry list, tail: Entry list): Entry list =
        head @ tail

    member _.For(sequence: seq<'T>, body: 'T -> Entry list): Entry list =
        let entries = ResizeArray<Entry>()

        for item in sequence do
            entries.AddRange(body item)

        List.ofSeq entries

    member _.Run(entries: Entry list): Service =
        let mutable currentImage = name
        let mutable ports = ([]: int list)
        let mutable environment = Map.empty<string, string>

        for entry in entries do
            match entry with
            | ImageEntry value -> currentImage <- value
            | PortEntry value -> ports <- value :: ports
            | EnvEntry(key, value) -> environment <- Map.add key value environment
            | _ -> ()

        {
            Name = name
            Image = currentImage
            Ports = List.rev ports
            Environment = environment
        }

let deployment name = DeploymentBuilder(name)
let service name = ServiceBuilder(name)
