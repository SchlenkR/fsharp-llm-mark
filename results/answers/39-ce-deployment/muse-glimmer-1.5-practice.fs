module Solution

open Given

type Entry =
    | Region of string
    | Image of string
    | Port of int
    | Env of string * string
    | ServiceEntry of Service

let region (value: string) : Entry = Region value
let image (value: string) : Entry = Image value
let port (value: int) : Entry = Port value
let env (key: string) (value: string) : Entry = Env(key, value)

type DeploymentBuilder(name: string) =
    member _.Yield(value: Entry) : Entry list = [value]
    member _.Yield(value: Service) : Entry list = [ServiceEntry value]
    member _.YieldFrom(values: Entry list) : Entry list = values
    member _.YieldFrom(values: Service list) : Entry list = List.map ServiceEntry values
    member _.YieldFromFinal(values: Entry list) : Entry list = values
    member _.YieldFromFinal(values: Service list) : Entry list = List.map ServiceEntry values
    member _.Zero() : Entry list = []
    member _.Delay(body: unit -> Entry list) : unit -> Entry list = body
    member _.Combine(first: Entry list, rest: unit -> Entry list) : Entry list = first @ rest ()
    member _.For(items: seq<'a>, body: 'a -> Entry list) : Entry list =
        items |> Seq.fold (fun acc item -> acc @ body item) []
    member _.Run(body: unit -> Entry list) : Deployment =
        let entries = body ()
        let rec loop region services entries =
            match entries with
            | [] -> { Name = name; Region = region; Services = List.rev services }
            | Region r :: rest -> loop r services rest
            | ServiceEntry s :: rest -> loop region (s :: services) rest
            | _ :: rest -> loop region services rest
        loop "eu" [] entries

type ServiceBuilder(name: string) =
    member _.Yield(value: Entry) : Entry list = [value]
    member _.YieldFrom(values: Entry list) : Entry list = values
    member _.YieldFromFinal(values: Entry list) : Entry list = values
    member _.Zero() : Entry list = []
    member _.Delay(body: unit -> Entry list) : unit -> Entry list = body
    member _.Combine(first: Entry list, rest: unit -> Entry list) : Entry list = first @ rest ()
    member _.For(items: seq<'a>, body: 'a -> Entry list) : Entry list =
        items |> Seq.fold (fun acc item -> acc @ body item) []
    member _.Run(body: unit -> Entry list) : Service =
        let entries = body ()
        let rec loop image ports env entries =
            match entries with
            | [] ->
                { Name = name
                  Image = defaultArg image name
                  Ports = List.rev ports
                  Environment = env }
            | Image i :: rest -> loop (Some i) ports env rest
            | Port p :: rest -> loop image (p :: ports) env rest
            | Env(k, v) :: rest -> loop image ports (Map.add k v env) rest
            | _ :: rest -> loop image ports env rest
        loop None [] Map.empty entries

let deployment (name: string) = DeploymentBuilder(name)
let service (name: string) = ServiceBuilder(name)
