module Solution

open Given

type ServiceEntry =
    | Image of string
    | Port of int
    | Env of string * string

type DeploymentEntry =
    | Region of string
    | DeployService of Service

type ServiceBuilder(name: string) =
    member _.Yield (x: 'T) : ServiceEntry list =
        match box x with
        | :? ServiceEntry as e -> [e]
        | _ -> failwith "Invalid service entry"

    member _.YieldFrom (xs: seq<'T>) : ServiceEntry list =
        xs
        |> Seq.map (fun x ->
            match box x with
            | :? ServiceEntry as e -> e
            | _ -> failwith "Invalid service entry")
        |> List.ofSeq

    member _.Zero() : ServiceEntry list = []

    member _.Combine(a: ServiceEntry list, b: ServiceEntry list) : ServiceEntry list =
        a @ b

    member _.Delay(f: unit -> ServiceEntry list) = f

    member _.Run(f: unit -> ServiceEntry list) : Service =
        let entries = f()
        let imageValue =
            entries
            |> List.choose (function Image i -> Some i | _ -> None)
            |> List.tryLast
            |> Option.defaultValue name
        let ports =
            entries
            |> List.choose (function Port p -> Some p | _ -> None)
        let environment =
            entries
            |> List.choose (function Env (k, v) -> Some (k, v) | _ -> None)
            |> Map.ofList
        { Name = name
          Image = imageValue
          Ports = ports
          Environment = environment }

    member _.For(xs: seq<'T>, f: 'T -> ServiceEntry list) : ServiceEntry list =
        xs |> Seq.collect f |> List.ofSeq

type DeploymentBuilder(name: string) =
    member _.Yield (x: 'T) : DeploymentEntry list =
        match box x with
        | :? DeploymentEntry as e -> [e]
        | :? Service as s -> [DeployService s]
        | _ -> failwith "Invalid deployment entry"

    member _.YieldFrom (xs: seq<'T>) : DeploymentEntry list =
        xs
        |> Seq.map (fun x ->
            match box x with
            | :? DeploymentEntry as e -> e
            | :? Service as s -> DeployService s
            | _ -> failwith "Invalid deployment entry")
        |> List.ofSeq

    member _.Zero() : DeploymentEntry list = []

    member _.Combine(a: DeploymentEntry list, b: DeploymentEntry list) : DeploymentEntry list =
        a @ b

    member _.Delay(f: unit -> DeploymentEntry list) = f

    member _.Run(f: unit -> DeploymentEntry list) : Deployment =
        let entries = f()
        let regionValue =
            entries
            |> List.choose (function Region r -> Some r | _ -> None)
            |> List.tryLast
            |> Option.defaultValue "eu"
        let services =
            entries
            |> List.choose (function DeployService s -> Some s | _ -> None)
        { Name = name
          Region = regionValue
          Services = services }

    member _.For(xs: seq<'T>, f: 'T -> DeploymentEntry list) : DeploymentEntry list =
        xs |> Seq.collect f |> List.ofSeq

let env (k: string) (v: string) : obj = box (Env (k, v))
let port (p: int) : obj = box (Port p)
let image (i: string) : obj = box (Image i)
let region (r: string) : obj = box (Region r)
let service (name: string) = ServiceBuilder(name)
let deployment (name: string) = DeploymentBuilder(name)
