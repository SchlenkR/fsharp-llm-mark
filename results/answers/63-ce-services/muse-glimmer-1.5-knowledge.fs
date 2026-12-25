module Solution

open Given

type ServiceEntry =
    | Image of string
    | Port of int
    | Env of string * string

type ServiceState = {
    Image: string option
    Ports: int list
    Environment: Map<string, string>
}

type ServiceComputation = ServiceState -> ServiceState

let private applyServiceEntry (state: ServiceState) (entry: ServiceEntry) : ServiceState =
    match entry with
    | Image img -> { state with Image = Some img }
    | Port p -> { state with Ports = state.Ports @ [ p ] }
    | Env (k, v) -> { state with Environment = Map.add k v state.Environment }

type ServiceBuilder(name: string) =
    member _.Delay(f: unit -> ServiceComputation) : ServiceComputation =
        fun state -> f() state

    member _.Bind<'a>(comp: ServiceComputation, f: 'a -> ServiceComputation) : ServiceComputation =
        fun state ->
            let state' = comp state
            f (Unchecked.defaultof<'a>) state'

    member _.Return<'a>(x: 'a) : ServiceComputation =
        fun state -> state

    member _.ReturnFrom(comp: ServiceComputation) : ServiceComputation = comp

    member _.Yield(entry: ServiceEntry) : ServiceComputation =
        fun state -> applyServiceEntry state entry

    member _.YieldFrom(entries: ServiceEntry list) : ServiceComputation =
        fun state -> List.fold applyServiceEntry state entries

    member _.For<'a>(seq: seq<'a>, f: 'a -> ServiceComputation) : ServiceComputation =
        fun state ->
            let mutable currentState = state
            for x in seq do
                currentState <- f x currentState
            currentState

    member _.While(cond: unit -> bool, body: unit -> ServiceComputation) : ServiceComputation =
        fun state ->
            let mutable currentState = state
            while cond() do
                currentState <- body() currentState
            currentState

    member _.Zero() : ServiceComputation =
        fun state -> state

    member _.Combine(first: ServiceComputation, second: ServiceComputation) : ServiceComputation =
        fun state -> second (first state)

    member _.Run(comp: ServiceComputation) : Service =
        let initial = { Image = None; Ports = []; Environment = Map.empty }
        let finalState = comp initial
        {
            Name = name
            Image = match finalState.Image with Some img -> img | None -> name
            Ports = finalState.Ports
            Environment = finalState.Environment
        }

type DeploymentEntry =
    | Region of string

type DeploymentState = {
    Region: string option
    Services: Service list
}

type DeploymentComputation = DeploymentState -> DeploymentState

let private applyDeploymentEntry (state: DeploymentState) (entry: DeploymentEntry) : DeploymentState =
    match entry with
    | Region r -> { state with Region = Some r }

type DeploymentBuilder(name: string) =
    member _.Delay(f: unit -> DeploymentComputation) : DeploymentComputation =
        fun state -> f() state

    member _.Bind<'a>(comp: DeploymentComputation, f: 'a -> DeploymentComputation) : DeploymentComputation =
        fun state ->
            let state' = comp state
            f (Unchecked.defaultof<'a>) state'

    member _.Return<'a>(x: 'a) : DeploymentComputation =
        fun state -> state

    member _.ReturnFrom(comp: DeploymentComputation) : DeploymentComputation = comp

    member _.Yield(svc: Service) : DeploymentComputation =
        fun state -> { state with Services = state.Services @ [ svc ] }

    member _.Yield(entry: DeploymentEntry) : DeploymentComputation =
        fun state -> applyDeploymentEntry state entry

    member _.YieldFrom(services: Service list) : DeploymentComputation =
        fun state -> { state with Services = state.Services @ services }

    member _.For<'a>(seq: seq<'a>, f: 'a -> DeploymentComputation) : DeploymentComputation =
        fun state ->
            let mutable currentState = state
            for x in seq do
                currentState <- f x currentState
            currentState

    member _.While(cond: unit -> bool, body: unit -> DeploymentComputation) : DeploymentComputation =
        fun state ->
            let mutable currentState = state
            while cond() do
                currentState <- body() currentState
            currentState

    member _.Zero() : DeploymentComputation =
        fun state -> state

    member _.Combine(first: DeploymentComputation, second: DeploymentComputation) : DeploymentComputation =
        fun state -> second (first state)

    member _.Run(comp: DeploymentComputation) : Deployment =
        let initial = { Region = None; Services = [] }
        let finalState = comp initial
        {
            Name = name
            Region = match finalState.Region with Some r -> r | None -> "eu"
            Services = finalState.Services
        }

let image (img: string) : ServiceEntry = Image img

let port (p: int) : ServiceEntry = Port p

let env (key: string) (value: string) : ServiceEntry = Env (key, value)

let region (r: string) : DeploymentEntry = Region r

let service (name: string) : ServiceBuilder = ServiceBuilder(name)

let deployment (name: string) : DeploymentBuilder = DeploymentBuilder(name)
