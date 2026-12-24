module Solution

open Given

let private entryPrefix =
    string (char 0) + "SOLUTION_DEPLOYMENT_ENTRY_9B8E5F2A4C1D46E7A3F0B2C9D8E1A573:"

let private regionTag = entryPrefix + "region"
let private imageTag = entryPrefix + "image"
let private portTag = entryPrefix + "port"
let private envTag = entryPrefix + "env"

let region (value: string) : Service =
    { Name = regionTag; Image = value; Ports = []; Environment = Map.empty }

let image (value: string) : Service =
    { Name = imageTag; Image = value; Ports = []; Environment = Map.empty }

let port (value: int) : Service =
    { Name = portTag; Image = ""; Ports = [ value ]; Environment = Map.empty }

let env (key: string) (value: string) : Service =
    { Name = envTag; Image = ""; Ports = []; Environment = Map.ofList [ (key, value) ] }

let private buildService (name: string) (entries: Service list) : Service =
    let initial =
        { Name = name; Image = name; Ports = []; Environment = Map.empty }

    let state =
        entries
        |> List.fold (fun current entry ->
            if entry.Name = imageTag then
                { current with Image = entry.Image }
            elif entry.Name = portTag then
                match entry.Ports with
                | [ value ] -> { current with Ports = value :: current.Ports }
                | _ -> current
            elif entry.Name = envTag then
                match Map.toList entry.Environment with
                | [ (key, value) ] ->
                    { current with Environment = Map.add key value current.Environment }
                | _ -> current
            else
                current) initial

    { state with Ports = List.rev state.Ports }

let private buildDeployment (name: string) (entries: Service list) : Deployment =
    let finalRegion, servicesRev =
        entries
        |> List.fold (fun (currentRegion, currentServices) entry ->
            if entry.Name = regionTag then
                (entry.Image, currentServices)
            elif entry.Name = imageTag || entry.Name = portTag || entry.Name = envTag then
                (currentRegion, currentServices)
            else
                (currentRegion, entry :: currentServices)) ("eu", [])

    { Name = name; Region = finalRegion; Services = List.rev servicesRev }

let private yieldOne (entry: Service) : (unit -> Service list) =
    fun () -> [ entry ]

let private yieldMany (entries: seq<Service>) : (unit -> Service list) =
    fun () -> List.ofSeq entries

let private delay (f: unit -> (unit -> Service list)) : (unit -> Service list) =
    fun () -> f () ()

let private combine (first: (unit -> Service list)) (second: (unit -> Service list)) : (unit -> Service list) =
    fun () ->
        let firstEntries = first ()
        let secondEntries = second ()

        match firstEntries, secondEntries with
        | [], entries | entries, [] -> entries
        | _ -> firstEntries @ secondEntries

let private zero () : (unit -> Service list) =
    fun () -> []

let private ifThenElse
    (condition: bool)
    (thenBranch: (unit -> Service list))
    (elseBranch: (unit -> Service list))
    : (unit -> Service list) =
    fun () -> if condition then thenBranch () else elseBranch ()

let private ifThen (condition: bool) (thenBranch: (unit -> Service list)) : (unit -> Service list) =
    fun () -> if condition then thenBranch () else []

let private forEach (items: seq<'T>) (body: 'T -> (unit -> Service list)) : (unit -> Service list) =
    fun () ->
        items
        |> Seq.collect (fun item -> body item ())
        |> List.ofSeq

type DeploymentBuilder(name: string) =
    member _.Yield(entry: Service) : (unit -> Service list) =
        yieldOne entry

    member _.Return(entry: Service) : (unit -> Service list) =
        yieldOne entry

    member _.YieldFrom(entries: seq<Service>) : (unit -> Service list) =
        yieldMany entries

    member _.ReturnFrom(entries: seq<Service>) : (unit -> Service list) =
        yieldMany entries

    member _.Delay(f: unit -> (unit -> Service list)) : (unit -> Service list) =
        delay f

    member _.Combine(first: (unit -> Service list), second: (unit -> Service list)) : (unit -> Service list) =
        combine first second

    member _.Zero() : (unit -> Service list) =
        zero ()

    member _.IfThenElse
        (
            condition: bool,
            thenBranch: (unit -> Service list),
            elseBranch: (unit -> Service list)
        ) : (unit -> Service list) =
        ifThenElse condition thenBranch elseBranch

    member _.IfThen(condition: bool, thenBranch: (unit -> Service list)) : (unit -> Service list) =
        ifThen condition thenBranch

    member _.For(items: seq<'T>, body: 'T -> (unit -> Service list)) : (unit -> Service list) =
        forEach items body

    member _.Run(computation: (unit -> Service list)) : Deployment =
        buildDeployment name (computation ())

type ServiceBuilder(name: string) =
    member _.Yield(entry: Service) : (unit -> Service list) =
        yieldOne entry

    member _.Return(entry: Service) : (unit -> Service list) =
        yieldOne entry

    member _.YieldFrom(entries: seq<Service>) : (unit -> Service list) =
        yieldMany entries

    member _.ReturnFrom(entries: seq<Service>) : (unit -> Service list) =
        yieldMany entries

    member _.Delay(f: unit -> (unit -> Service list)) : (unit -> Service list) =
        delay f

    member _.Combine(first: (unit -> Service list), second: (unit -> Service list)) : (unit -> Service list) =
        combine first second

    member _.Zero() : (unit -> Service list) =
        zero ()

    member _.IfThenElse
        (
            condition: bool,
            thenBranch: (unit -> Service list),
            elseBranch: (unit -> Service list)
        ) : (unit -> Service list) =
        ifThenElse condition thenBranch elseBranch

    member _.IfThen(condition: bool, thenBranch: (unit -> Service list)) : (unit -> Service list) =
        ifThen condition thenBranch

    member _.For(items: seq<'T>, body: 'T -> (unit -> Service list)) : (unit -> Service list) =
        forEach items body

    member _.Run(computation: (unit -> Service list)) : Service =
        buildService name (computation ())

let deployment (name: string) = DeploymentBuilder(name)
let service (name: string) = ServiceBuilder(name)
