module Solution

open Given

type Entry =
    | Image of string
    | Port of int
    | Env of string * string
    | Region of string
    | ServiceEntry of Service

let image (value: string) : Entry = Image value
let port (value: int) : Entry = Port value
let env (key: string) (value: string) : Entry = Env(key, value)
let region (value: string) : Entry = Region value

type ServiceBuilder() =
    member _.Yield(entry: Entry) : Entry list = [ entry ]
    member _.YieldFrom(entries: Entry list) : Entry list = entries
    member _.Zero() : Entry list = []
    member _.Delay(f: unit -> Entry list) : Entry list = f ()
    member _.Combine(first: Entry list, second: Entry list) : Entry list = first @ second
    member _.For(xs: seq<'a>, body: 'a -> Entry list) : Entry list =
        xs |> Seq.collect body |> Seq.toList
    member _.While(cond: unit -> bool, body: unit -> Entry list) : Entry list =
        let rec loop acc =
            if cond () then
                loop (acc @ body ())
            else
                acc
        loop []
    member _.Run(name: string, entries: Entry list) : Service =
        let rec loop image ports env entries =
            match entries with
            | [] -> (image, List.rev ports, env)
            | Image value :: rest -> loop value ports env rest
            | Port value :: rest -> loop image (value :: ports) env rest
            | Env(key, value) :: rest -> loop image ports (Map.add key value env) rest
            | _ :: rest -> loop image ports env rest
        let image, ports, environment = loop name [] Map.empty entries
        { Name = name; Image = image; Ports = ports; Environment = environment }

type DeploymentBuilder() =
    member _.Yield(entry: Entry) : Entry list = [ entry ]
    member _.Yield(service: Service) : Entry list = [ ServiceEntry service ]
    member _.YieldFrom(entries: Entry list) : Entry list = entries
    member _.YieldFrom(services: Service list) : Entry list =
        services |> List.map ServiceEntry
    member _.Zero() : Entry list = []
    member _.Delay(f: unit -> Entry list) : Entry list = f ()
    member _.Combine(first: Entry list, second: Entry list) : Entry list = first @ second
    member _.For(xs: seq<'a>, body: 'a -> Entry list) : Entry list =
        xs |> Seq.collect body |> Seq.toList
    member _.While(cond: unit -> bool, body: unit -> Entry list) : Entry list =
        let rec loop acc =
            if cond () then
                loop (acc @ body ())
            else
                acc
        loop []
    member _.Run(name: string, entries: Entry list) : Deployment =
        let rec loop region services entries =
            match entries with
            | [] -> (region, List.rev services)
            | Region value :: rest -> loop value services rest
            | ServiceEntry service :: rest -> loop region (service :: services) rest
            | _ :: rest -> loop region services rest
        let region, services = loop "eu" [] entries
        { Name = name; Region = region; Services = services }

let service (name: string) : ServiceBuilder = ServiceBuilder()
let deployment (name: string) : DeploymentBuilder = DeploymentBuilder()
