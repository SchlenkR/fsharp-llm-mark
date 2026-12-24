module Solution

open Given

/// Internal representation of a single entry inside a block.
type Entry =
    | Region of string
    | Image of string
    | Port of int
    | Env of string * string
    | Svc of Service

let region (r: string) : Entry = Region r
let image (i: string) : Entry = Image i
let port (p: int) : Entry = Port p
let env (k: string) (v: string) : Entry = Env(k, v)

type ServiceBuilder(name: string) =
    member _.Yield(e: Entry) : Entry list = [ e ]
    member _.YieldFrom(es: Entry seq) : Entry list = List.ofSeq es
    member _.Zero() : Entry list = []
    member _.Combine(a: Entry list, b: Entry list) : Entry list = a @ b
    member _.Delay(f: unit -> Entry list) : Entry list = f ()
    member _.For(xs: 'a seq, f: 'a -> Entry list) : Entry list = xs |> Seq.collect f |> List.ofSeq
    member _.Run(es: Entry list) : Service =
        let img =
            es
            |> List.rev
            |> List.tryPick (function
                | Image i -> Some i
                | _ -> None)
            |> Option.defaultValue name
        let ports =
            es
            |> List.choose (function
                | Port p -> Some p
                | _ -> None)
        let environment =
            es
            |> List.choose (function
                | Env(k, v) -> Some(k, v)
                | _ -> None)
            |> Map.ofList
        { Name = name
          Image = img
          Ports = ports
          Environment = environment }

type DeploymentBuilder(name: string) =
    member _.Yield(e: Entry) : Entry list = [ e ]
    member _.Yield(s: Service) : Entry list = [ Svc s ]
    member _.YieldFrom(es: Entry seq) : Entry list = List.ofSeq es
    member _.YieldFrom(ss: Service seq) : Entry list = ss |> Seq.map Svc |> List.ofSeq
    member _.Zero() : Entry list = []
    member _.Combine(a: Entry list, b: Entry list) : Entry list = a @ b
    member _.Delay(f: unit -> Entry list) : Entry list = f ()
    member _.For(xs: 'a seq, f: 'a -> Entry list) : Entry list = xs |> Seq.collect f |> List.ofSeq
    member _.Run(es: Entry list) : Deployment =
        let reg =
            es
            |> List.rev
            |> List.tryPick (function
                | Region r -> Some r
                | _ -> None)
            |> Option.defaultValue "eu"
        let services =
            es
            |> List.choose (function
                | Svc s -> Some s
                | _ -> None)
        { Name = name
          Region = reg
          Services = services }

let service (name: string) = ServiceBuilder(name)
let deployment (name: string) = DeploymentBuilder(name)
