module Solution

open Given

type Entry =
    | Region of string
    | Image of string
    | Port of int
    | Env of string * string

let region value = Region value
let image value = Image value
let port value = Port value
let env key value = Env(key, value)

type Block =
    {
        Entries: ResizeArray<Entry>
        Services: ResizeArray<Service>
    }

let emptyBlock () =
    { Entries = ResizeArray<Entry>()
      Services = ResizeArray<Service>() }

let addEntries entries block =
    block.Entries.AddRange(entries)
    block

let addServices services block =
    block.Services.AddRange(services)
    block

let combine first rest =
    let second = rest ()
    first.Entries.AddRange(second.Entries)
    first.Services.AddRange(second.Services)
    first

type ServiceBuilder(name: string) =
    member _.Yield(entry: Entry) = addEntries [ entry ] (emptyBlock ())
    member _.Yield(service: Service) = addServices [ service ] (emptyBlock ())
    member _.YieldFrom(entries: Entry list) = addEntries entries (emptyBlock ())
    member _.YieldFrom(services: Service list) = addServices services (emptyBlock ())
    member _.Zero() = emptyBlock ()
    member _.Delay(body: unit -> Block) = body
    member _.Combine(first: Block, rest: unit -> Block) = combine first rest
    member _.For(items: seq<'a>, body: 'a -> Block) =
        items
        |> Seq.fold (fun state item -> combine state (fun () -> body item)) (emptyBlock ())
    member _.Run(body: unit -> Block) =
        let block = body ()
        let mutable serviceImage = name
        let mutable ports = []
        let mutable environment = Map.empty

        for entry in block.Entries do
            match entry with
            | Image value -> serviceImage <- value
            | Port value -> ports <- value :: ports
            | Env(key, value) -> environment <- Map.add key value environment
            | Region _ -> ()

        {
            Name = name
            Image = serviceImage
            Ports = List.rev ports
            Environment = environment
        }

type DeploymentBuilder(name: string) =
    member _.Yield(entry: Entry) = addEntries [ entry ] (emptyBlock ())
    member _.Yield(service: Service) = addServices [ service ] (emptyBlock ())
    member _.YieldFrom(entries: Entry list) = addEntries entries (emptyBlock ())
    member _.YieldFrom(services: Service list) = addServices services (emptyBlock ())
    member _.Zero() = emptyBlock ()
    member _.Delay(body: unit -> Block) = body
    member _.Combine(first: Block, rest: unit -> Block) = combine first rest
    member _.For(items: seq<'a>, body: 'a -> Block) =
        items
        |> Seq.fold (fun state item -> combine state (fun () -> body item)) (emptyBlock ())
    member _.Run(body: unit -> Block) =
        let block = body ()
        let mutable deploymentRegion = "eu"

        for entry in block.Entries do
            match entry with
            | Region value -> deploymentRegion <- value
            | _ -> ()

        {
            Name = name
            Region = deploymentRegion
            Services = List.ofSeq block.Services
        }

let service name = ServiceBuilder(name)
let deployment name = DeploymentBuilder(name)
