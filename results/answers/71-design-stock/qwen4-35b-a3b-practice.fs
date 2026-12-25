module Solution

open Given

/// One moment in the life of a warehouse.
///
/// `Pieces` counts every piece that is in the warehouse, whether it is free or
/// set aside for an order. `SetAsides` says, for every order, how many pieces
/// of each item are set aside for it. The free pieces are kept nowhere: they
/// are exactly the pieces that no order has set aside, so they are worked out
/// when they are asked for rather than stored next to the total.
type private Ledger =
    { Pieces: Map<Item, int>
      SetAsides: Map<Order, Map<Item, int>> }

/// A warehouse as the other files see it: the ledger of the present moment and
/// the ledgers of the moments before it, newest first. Every operation that
/// changes something pushes the ledger it started from, so `undo` can walk back
/// through the operations that have not been taken back yet.
type Warehouse =
    private { Now: Ledger
              Before: Ledger list }

module Warehouse =

    /// How many pieces of one item a map of pieces holds.
    let private pieceCount (pieces: Map<Item, int>) (item: Item) : int =
        Map.tryFind item pieces |> Option.defaultValue 0

    /// How many pieces of one item the warehouse holds altogether.
    let private totalOf (ledger: Ledger) (item: Item) : int =
        pieceCount ledger.Pieces item

    /// How many pieces of one item every order has set aside together.
    let private reservedOf (ledger: Ledger) (item: Item) : int =
        ledger.SetAsides
        |> Map.fold
            (fun reserved _ items -> reserved + pieceCount items item)
            0

    /// How many pieces of one item are free, that is not set aside.
    let private freeOf (ledger: Ledger) (item: Item) : int =
        totalOf ledger item - reservedOf ledger item

    /// Adds one piece-count to the map of pieces, dropping items that hold none.
    let private addPieces (pieces: Map<Item, int>) (item: Item) (quantity: int) : Map<Item, int> =
        let count = pieceCount pieces item + quantity
        if count > 0 then Map.add item count pieces else Map.remove item pieces

    /// Adds one reservation to the pieces an order has set aside.
    let private setAside (ledger: Ledger) (order: Order) (item: Item) (quantity: int) : Ledger =
        let items = ledger.SetAsides |> Map.tryFind order |> Option.defaultValue Map.empty
        let items = addPieces items item quantity
        { ledger with SetAsides = Map.add order items ledger.SetAsides }

    /// Moves on from a warehouse, keeping the ledger we came from for undo.
    let private step (warehouse: Warehouse) (now: Ledger) : Warehouse =
        { Now = now; Before = warehouse.Now :: warehouse.Before }

    /// A warehouse with no pieces and no reservations.
    let empty : Warehouse =
        { Now = { Pieces = Map.empty; SetAsides = Map.empty }
          Before = [] }

    /// Adds pieces of an item to the warehouse.
    let receive (quantity: int) (item: Item) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        if quantity < 1 then
            Error InvalidQuantity
        else
            let ledger = warehouse.Now
            Ok (step warehouse { ledger with Pieces = addPieces ledger.Pieces item quantity })

    /// Sets free pieces of an item aside for an order. An order may reserve the
    /// same item more than once; each reservation is kept beside the others.
    let reserve (order: Order) (quantity: int) (item: Item) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        if quantity < 1 then
            Error InvalidQuantity
        else
            let ledger = warehouse.Now
            let free = freeOf ledger item
            if quantity > free then
                Error (NotEnough free)
            else
                Ok (step warehouse (setAside ledger order item quantity))

    /// Lets every piece reserved for an order leave the warehouse.
    let ship (order: Order) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        let ledger = warehouse.Now
        match Map.tryFind order ledger.SetAsides with
        | None -> Error NothingReserved
        | Some items ->
            let pieces = items |> Map.fold (fun pieces item quantity -> addPieces pieces item -quantity) ledger.Pieces
            Ok (step warehouse { Pieces = pieces; SetAsides = Map.remove order ledger.SetAsides })

    /// Gives back every piece reserved for an order, which becomes free again.
    let cancel (order: Order) (warehouse: Warehouse) : Result<Warehouse, Problem> =
        let ledger = warehouse.Now
        match Map.tryFind order ledger.SetAsides with
        | None -> Error NothingReserved
        | Some _ -> Ok (step warehouse { ledger with SetAsides = Map.remove order ledger.SetAsides })

    /// Takes back the latest receive, reserve, ship or cancel that has not been
    /// taken back yet. Repeated calls go further back.
    let undo (warehouse: Warehouse) : Result<Warehouse, Problem> =
        match warehouse.Before with
        | [] -> Error NothingToUndo
        | before :: older -> Ok { Now = before; Before = older }

    /// The pieces of one item: all of them, and those that are not reserved.
    /// An item that was never received has none.
    let stock (item: Item) (warehouse: Warehouse) : Stock =
        let total = totalOf warehouse.Now item
        { Total = total; Free = total - reservedOf warehouse.Now item }
