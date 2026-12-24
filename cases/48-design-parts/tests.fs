open Given

let part = PartNumber

let orFail result =
    match result with
    | Ok catalog -> catalog
    | Error error -> failwithf "Expected a catalog, got %A" error

let errorOf (result: Result<Catalog, CatalogError>) =
    match result with
    | Ok _ -> None
    | Error error -> Some error

let within milliseconds (work: unit -> 'a) =
    let running = Threading.Tasks.Task.Run<'a>(Func<'a> work)
    if not (running.Wait(milliseconds: int)) then failwithf "Expected an answer within %i ms" milliseconds
    running.Result

let catalog = orFail Contract.workshop
equal [Some 38m; Some 0.25m; None] (Contract.costs [Contract.wheel; Contract.spoke; part "saddle"] catalog)

let dearer = catalog |> Catalog.buy 1m Contract.spoke |> orFail
equal ([Some 62m], [Some 38m]) (Contract.costs [Contract.wheel] dearer, Contract.costs [Contract.wheel] catalog)

let twice = catalog |> Catalog.assemble [Contract.spoke, 1; Contract.rim, 1; Contract.spoke, 2] (part "toy") |> orFail
equal [Some 30.75m] (Contract.costs [part "toy"] twice)
equal (Some 0m) (Catalog.empty |> Catalog.buy 0m (part "gift") |> orFail |> Catalog.cost (part "gift"))

// The LLM does not see the checks from here on.

let assemble components name = catalog |> Catalog.assemble [for component, quantity in components -> part component, quantity] (part name) |> errorOf

equal (Some NegativePrice) (catalog |> Catalog.buy -0.01m (part "x") |> errorOf)
equal (Some NoComponents) (assemble [] "x")
equal (Some (InvalidQuantity (part "rim"))) (assemble ["ghost", 1; "rim", 0; "spoke", -1] "x")
equal (Some (UnknownPart (part "ghost"))) (assemble ["rim", 1; "ghost", 1; "other", 1] "x")
equal (Some (UnknownPart (part "x"))) (assemble ["x", 1] "x")
equal (Some (Cycle [part "wheel"])) (assemble ["rim", 1; "wheel", 1] "wheel")

let bike = catalog |> Catalog.assemble [Contract.wheel, 2] (part "bike") |> orFail
equal (Some (Cycle [part "rim"; part "bike"; part "wheel"])) (bike |> Catalog.assemble [Contract.spoke, 1; part "bike", 1] Contract.rim |> errorOf)

type Entry =
    | Price of decimal
    | Built of (int * int) list

let name number = part $"p{number}"

let anySteps (random: Random) =
    let buy number = number, Price (decimal (random.Next(-1, 20)))
    let build number = number, Built (List.init (random.Next 4) (fun _ -> random.Next 5, random.Next(0, 4)))
    List.map buy [0..random.Next 5] @ List.init 15 (fun _ -> pick random [buy; build; build] (random.Next 5))

let rec costIn (model: Map<int, Entry>) number =
    match model[number] with
    | Price price -> price
    | Built components -> components |> List.sumBy (fun (inner, quantity) -> decimal quantity * costIn model inner)

let uses' (model: Map<int, Entry>) outer inner =
    match Map.tryFind outer model with
    | Some (Built components) -> List.exists (fun (it, _) -> it = inner) components
    | _ -> false

let rec reaches model depth target number =
    number = target || (depth > 0 && [0..4] |> List.exists (fun inner -> uses' model number inner && reaches model (depth - 1) target inner))

let enter (number, entry) catalog =
    match entry with
    | Price price -> Catalog.buy price (name number) catalog
    | Built components -> Catalog.assemble [for inner, quantity in components -> name inner, quantity] (name number) catalog

samples 400 anySteps (fun steps ->
    let step (catalog, model: Map<int, Entry>) (number, entry) =
        let changed = Map.add number entry model
        let result = enter (number, entry) catalog

        let expected =
            match entry with
            | Price price when price < 0m -> Some NegativePrice
            | Price _ -> None
            | Built [] -> Some NoComponents
            | Built components ->
                match List.tryFind (fun (_, quantity) -> quantity < 1) components, List.tryFind (fun (inner, _) -> not (model.ContainsKey inner)) components with
                | Some (inner, _), _ -> Some (InvalidQuantity (name inner))
                | None, Some (inner, _) -> Some (UnknownPart (name inner))
                | None, None when components |> List.exists (fst >> reaches model 5 number) -> Some (Cycle [])
                | None, None -> None

        match expected, result with
        | None, Ok next ->
            for known in 0..4 do
                let cost = if changed.ContainsKey known then Some (costIn changed known) else None
                equal cost (Catalog.cost (name known) next)

            next, changed
        | Some (Cycle _), Error (Cycle found) ->
            let numbers = found |> List.map (fun (PartNumber text) -> int (text.Substring 1))
            equal (number, List.distinct numbers) (List.head numbers, numbers)
            equal true (List.pairwise (numbers @ [number]) |> List.forall (fun (outer, inner) -> uses' changed outer inner))
            catalog, model
        | _ ->
            equal expected (errorOf result)
            catalog, model

    List.fold step (Catalog.empty, Map.empty) steps |> ignore)

let level catalog number =
    let below = [part $"a{number - 1}", 1; part $"b{number - 1}", 1]
    catalog |> Catalog.assemble below (part $"a{number}") |> Result.bind (Catalog.assemble below (part $"b{number}")) |> orFail

let start = Catalog.empty |> Catalog.buy 1m (part "a0") |> Result.bind (Catalog.buy 1m (part "b0")) |> orFail

let tower =
    within 5000 (fun () ->
        let tower = List.fold level start [1..40]
        equal (Some (pown 2m 40)) (Catalog.cost (part "a40") tower)
        equal None (tower |> Catalog.assemble [part "b40", 1] (part "top") |> errorOf)
        tower)

equal ([], []) (openings typeof<Catalog>, leaks typeof<Catalog>)
