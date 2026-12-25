open Given

let orFail result =
    match result with
    | Ok warehouse -> warehouse
    | Error problem -> failwithf "Expected a warehouse, got %A" problem

let problemOf (result: Result<Warehouse, Problem>) =
    match result with
    | Ok _ -> None
    | Error problem -> Some problem

let screw = Item "screw"
let after steps warehouse = List.fold (fun state step -> state |> step |> orFail) warehouse steps
let stock total free = { Total = total; Free = free }
let bolt, nut, ada, bo = Contract.bolt, Contract.nut, Contract.ada, Contract.bo

// Reserved pieces are in the warehouse but not free
let reserved = orFail Contract.reserved
equal [stock 10 7; stock 0 0] (Contract.stocks [bolt; nut] reserved)
equal [stock 10 7] (Contract.stocks [bolt] (orFail Contract.shippedByMistake))
// Only free pieces can be reserved
equal (Some (NotEnough 7)) (reserved |> Warehouse.reserve bo 8 bolt |> problemOf)
equal (Some (NotEnough 0)) (reserved |> Warehouse.reserve bo 1 nut |> problemOf)
equal (Some InvalidQuantity) (reserved |> Warehouse.receive 0 bolt |> problemOf)
// Shipping and cancelling concern every item of one order
let two = reserved |> after [Warehouse.receive 5 nut; Warehouse.reserve ada 2 nut; Warehouse.reserve bo 1 bolt; Warehouse.reserve ada 1 bolt]
equal [stock 6 5; stock 3 3] (two |> after [Warehouse.ship ada] |> Contract.stocks [bolt; nut])
equal [stock 10 9; stock 5 5] (two |> after [Warehouse.cancel ada] |> Contract.stocks [bolt; nut])
equal (Some NothingReserved) (two |> after [Warehouse.ship ada] |> Warehouse.ship ada |> problemOf)
// The warehouse passed in stays as it was
equal [stock 10 5; stock 5 3] (Contract.stocks [bolt; nut] two)
equal (Some NothingToUndo) (Warehouse.undo Warehouse.empty |> problemOf)

// The LLM does not see the checks from here on.

equal (Some InvalidQuantity) (reserved |> Warehouse.reserve bo 0 bolt |> problemOf)
equal (Some InvalidQuantity) (reserved |> Warehouse.reserve bo -1 nut |> problemOf)
equal (Some NothingReserved) (reserved |> Warehouse.cancel bo |> problemOf)

type Step =
    | Receive of int * Item
    | Reserve of Order * int * Item
    | Ship of Order
    | Cancel of Order
    | Undo

type Model = { Pieces: (Item * int) list; Held: (Order * Item * int) list }

let countOf item pieces = pieces |> List.sumBy (fun (it, quantity) -> if it = item then quantity else 0)

let stockIn model item =
    let total = countOf item model.Pieces
    let held = model.Held |> List.map (fun (_, it, quantity) -> it, quantity) |> countOf item
    { Total = total; Free = total - held }

let expected step (model, earlier) =
    let release order ship =
        match model.Held |> List.partition (fun (it, _, _) -> it = order) with
        | [], _ -> Error NothingReserved
        | gone, kept -> Ok ({ Pieces = (if ship then [for _, item, quantity in gone -> item, -quantity] else []) @ model.Pieces; Held = kept }, model :: earlier)

    match step, earlier with
    | Receive (quantity, _), _
    | Reserve (_, quantity, _), _ when quantity < 1 -> Error InvalidQuantity
    | Receive (quantity, item), _ -> Ok ({ model with Pieces = (item, quantity) :: model.Pieces }, model :: earlier)
    | Reserve (order, quantity, item), _ ->
        let free = (stockIn model item).Free
        if quantity > free then Error (NotEnough free) else Ok ({ model with Held = (order, item, quantity) :: model.Held }, model :: earlier)
    | Ship order, _ -> release order true
    | Cancel order, _ -> release order false
    | Undo, previous :: older -> Ok (previous, older)
    | Undo, [] -> Error NothingToUndo

let act step warehouse =
    match step with
    | Receive (quantity, item) -> Warehouse.receive quantity item warehouse
    | Reserve (order, quantity, item) -> Warehouse.reserve order quantity item warehouse
    | Ship order -> Warehouse.ship order warehouse
    | Cancel order -> Warehouse.cancel order warehouse
    | Undo -> Warehouse.undo warehouse

let anyStep (random: Random) =
    let item = pick random [bolt; nut; screw]
    let order = pick random [ada; bo; Order "cy"]
    let quantity = random.Next(0, 7)
    pick random [Receive (quantity, item); Reserve (order, quantity, item); Reserve (order, quantity, item); Ship order; Cancel order; Undo; Undo]

samples 400 (fun random -> List.init 40 (fun _ -> anyStep random)) (fun steps ->
    let run (warehouse, state) step =
        let before = Contract.stocks [bolt; nut; screw] warehouse

        let next =
            match act step warehouse, expected step state with
            | Ok changed, Ok next -> changed, next
            | Error found, Error problem ->
                equal problem found
                warehouse, state
            | found, wanted -> failwithf "%A: expected %A, got %A" step (Result.map ignore wanted) (Result.map ignore found)

        equal before (Contract.stocks [bolt; nut; screw] warehouse)
        equal (List.map (stockIn (fst (snd next))) [bolt; nut; screw]) (Contract.stocks [bolt; nut; screw] (fst next))
        next

    steps |> List.fold run (Warehouse.empty, ({ Pieces = []; Held = [] }, [])) |> ignore)

equal ([], []) (openings typeof<Warehouse>, leaks typeof<Warehouse>)
