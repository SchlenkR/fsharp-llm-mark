module Solution

open Given
open System.Collections.Generic

/// The way a single part is recorded in a catalog.
type private Entry =
    | Bought of decimal
    | Assembled of (PartNumber * int) list

/// An immutable set of parts.
///
/// A catalog is only ever produced by Catalog.empty, Catalog.buy and
/// Catalog.assemble, and each of those refuses a negative price, an empty
/// component list, a quantity below one, a component that is not in the
/// catalog yet and a part that would end up inside itself. A catalog that
/// exists is therefore free of cycles and of unknown components, and no
/// other code can build one or change one.
type Catalog = private | CatalogItems of Map<PartNumber, Entry>

module Catalog =

    /// Adds together the quantities of the components that are listed twice.
    let private mergeComponents (components: (PartNumber * int) list) : (PartNumber * int) list =
        let quantities = Dictionary<PartNumber, int>()
        let order = ResizeArray<PartNumber>()
        for (part, quantity) in components do
            match quantities.TryGetValue part with
            | true, total -> quantities.[part] <- total + quantity
            | false, _ ->
                quantities.[part] <- quantity
                order.Add part
        order |> Seq.map (fun part -> part, quantities.[part]) |> Seq.toList

    /// The cost of a part. Every part of the catalog is looked at once,
    /// however many assemblies above it share that part.
    let private costOf (entries: Map<PartNumber, Entry>) (memo: Dictionary<PartNumber, decimal>) (part: PartNumber) : decimal option =
        match memo.TryGetValue part with
        | true, cost -> Some cost
        | false, _ ->
            match Map.tryFind part entries with
            | None -> None
            | Some (Bought price) ->
                memo.[part] <- price
                Some price
            | Some (Assembled components) ->
                let mutable total = 0m
                let mutable complete = true
                for (component, quantity) in components do
                    match costOf entries memo component with
                    | Some cost -> total <- total + decimal quantity * cost
                    | None -> complete <- false
                if complete then
                    memo.[part] <- total
                    Some total
                else
                    None

    /// For every part, the parts of the catalog that list it as a component.
    let private containersOf (entries: Map<PartNumber, Entry>) : Dictionary<PartNumber, ResizeArray<PartNumber>> =
        let containers = Dictionary<PartNumber, ResizeArray<PartNumber>>()
        for entry in entries do
            match entry.Value with
            | Assembled components ->
                for (component, _) in components do
                    match containers.TryGetValue component with
                    | true, parts -> parts.Add entry.Key
                    | false, _ -> containers.[component] <- ResizeArray [| entry.Key |]
            | Bought _ -> ()
        containers

    /// The parts of the cycle that would close if the part were entered with
    /// the given components, or None while the part stays outside any cycle.
    /// The first entry is the part to enter, every part contains the next one
    /// and the last one contains the first.
    let private findCycle (part: PartNumber) (components: (PartNumber * int) list) (entries: Map<PartNumber, Entry>) : PartNumber list option =
        if components |> List.exists (fun (component, _) -> component = part) then
            Some [ part ]
        else
            let containers = containersOf entries
            // Walk the catalog backwards from the part. Everything that is
            // reached can reach the part, and the walk records who contains
            // whom, so a path back to the part can be read off it.
            let contains = Dictionary<PartNumber, PartNumber>()
            contains.[part] <- part
            let pending = Stack<PartNumber>()
            pending.Push part
            while pending.Count > 0 do
                let current = pending.Pop()
                match containers.TryGetValue current with
                | true, nexts ->
                    for next in nexts do
                        if not (contains.ContainsKey next) then
                            contains.[next] <- current
                            pending.Push next
                | false, _ -> ()
            components
            |> List.tryPick (fun (component, _) ->
                if contains.ContainsKey component then
                    let cycle = ResizeArray<PartNumber>()
                    let mutable current = component
                    while current <> part do
                        cycle.Add current
                        current <- contains.[current]
                    Some (part :: Seq.toList cycle)
                else
                    None)

    /// A catalog without parts.
    let empty = CatalogItems Map.empty

    /// Records a part that is bought for a price, replacing any earlier entry.
    let buy (part: PartNumber) (price: decimal) (catalog: Catalog) : Result<Catalog, CatalogError> =
        if price < 0m then
            Error NegativePrice
        else
            match catalog with
            | CatalogItems entries -> Ok (CatalogItems (Map.add part (Bought price) entries))

    /// Records a part that is put together from the components given,
    /// replacing any earlier entry.
    let assemble (part: PartNumber) (components: (PartNumber * int) list) (catalog: Catalog) : Result<Catalog, CatalogError> =
        match components with
        | [] -> Error NoComponents
        | _ ->
            match components |> List.tryFind (fun (_, quantity) -> quantity < 1) with
            | Some (component, _) -> Error (InvalidQuantity component)
            | None ->
                match catalog with
                | CatalogItems entries ->
                    match components |> List.tryFind (fun (component, _) -> not (Map.containsKey component entries)) with
                    | Some (component, _) -> Error (UnknownPart component)
                    | None ->
                        let merged = mergeComponents components
                        match findCycle part merged entries with
                        | Some cycle -> Error (Cycle cycle)
                        | None -> Ok (CatalogItems (Map.add part (Assembled merged) entries))

    /// What one unit of a part costs in the catalog, or None when the part is
    /// not in the catalog.
    let cost (part: PartNumber) (catalog: Catalog) : decimal option =
        match catalog with
        | CatalogItems entries -> costOf entries (Dictionary<PartNumber, decimal>()) part
