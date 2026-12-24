module Solution

open Given

type BlockEntry =
    | RegionValue of string
    | ImageValue of string
    | PortValue of int
    | EnvValue of string * string
    | ServiceValue of Service

type ServiceBuilder(name: string) =
    member _.Yield(entry: BlockEntry) : BlockEntry list = [ entry ]
    member _.YieldFrom(entries: seq<BlockEntry>) : BlockEntry list = List.ofSeq entries
    member _.Zero() : BlockEntry list = []
    member _.Combine(first: BlockEntry list, second: BlockEntry list) : BlockEntry list = first @ second
    member _.Delay(f: unit -> BlockEntry list) : BlockEntry list = f()

    member _.For(sequence: seq<'T>, body: 'T -> BlockEntry list) : BlockEntry list =
        sequence
        |> Seq.collect (fun item -> body item :> seq<BlockEntry>)
        |> List.ofSeq

    member _.Run(entries: BlockEntry list) : Service =
        let mutable image = name
        let mutable ports = []
        let mutable environment = Map.empty<string, string>

        for entry in entries do
            match entry with
            | ImageValue value -> image <- value
            | PortValue value -> ports <- value :: ports
            | EnvValue(key, value) -> environment <- Map.add key value environment
            | _ -> ()

        {
            Name = name
            Image = image
            Ports = List.rev ports
            Environment = environment
        }

type DeploymentBuilder(name: string) =
    member _.Yield(entry: BlockEntry) : BlockEntry list = [ entry ]
    member _.Yield(service: Service) : BlockEntry list = [ ServiceValue service ]
    member _.YieldFrom(entries: seq<BlockEntry>) : BlockEntry list = List.ofSeq entries
    member _.Zero() : BlockEntry list = []
    member _.Combine(first: BlockEntry list, second: BlockEntry list) : BlockEntry list = first @ second
    member _.Delay(f: unit -> BlockEntry list) : BlockEntry list = f()

    member _.For(sequence: seq<'T>, body: 'T -> BlockEntry list) : BlockEntry list =
        sequence
        |> Seq.collect (fun item -> body item :> seq<BlockEntry>)
        |> List.ofSeq

    member _.Run(entries: BlockEntry list) : Deployment =
        let mutable region = "eu"
        let mutable services = []

        for entry in entries do
            match entry with
            | RegionValue value -> region <- value
            | ServiceValue service -> services <- service :: services
            | _ -> ()

        {
            Name = name
            Region = region
            Services = List.rev services
        }

let service name = ServiceBuilder(name)
let deployment name = DeploymentBuilder(name)

let region value = RegionValue value
let image value = ImageValue value
let port value = PortValue value
let env key value = EnvValue(key, value)
