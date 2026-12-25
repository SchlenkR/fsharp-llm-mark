module Solution

open Given

type Change<'target> = private Change of ('target -> 'target)

let private apply target (Change change) = change target

let image name = Change(fun (service: Service) -> { service with Image = name })
let port number = Change(fun service -> { service with Ports = number :: service.Ports })
let env key value = Change(fun service -> { service with Environment = Map.add key value service.Environment })
let region name = Change(fun deployment -> { deployment with Region = name })
let private includeService service = Change(fun deployment -> { deployment with Services = service :: deployment.Services })

type ChangesBuilder<'target>() =
    member _.Yield(change: Change<'target>) = change
    member _.YieldFrom(changes: Change<'target> list) = Change(fun target -> List.fold apply target changes)
    member _.Zero() : Change<'target> = Change id
    member _.Delay(body: unit -> Change<'target>) = Change(fun target -> apply target (body ()))
    member _.Combine(Change first: Change<'target>, Change rest: Change<'target>) = Change(first >> rest)

    member _.For(items: 'item seq, body: 'item -> Change<'target>) =
        Change(fun target -> items |> Seq.fold (fun state item -> apply state (body item)) target)

type ServiceBuilder(name: string) =
    inherit ChangesBuilder<Service>()

    member _.Run(change: Change<Service>) =
        let service = apply { Name = name; Image = name; Ports = []; Environment = Map.empty } change
        { service with Ports = List.rev service.Ports }

type DeploymentBuilder(name: string) =
    inherit ChangesBuilder<Deployment>()
    member _.Yield(service: Service) = includeService service
    member this.YieldFrom(services: Service list) = this.YieldFrom(List.map includeService services)

    member _.Run(change: Change<Deployment>) =
        let deployment = apply { Name = name; Region = "eu"; Services = [] } change
        { deployment with Services = List.rev deployment.Services }

let service name = ServiceBuilder name
let deployment name = DeploymentBuilder name
