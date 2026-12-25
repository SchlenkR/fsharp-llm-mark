module Solution

open Given
open System.Collections.Generic

/// How a part is obtained: bought for a price, or assembled from other parts.
type private Entry =
    | Bought of price: decimal
    | Assembled of components: (PartNumber * int) list

/// A parts catalog. Entries can only be added with Catalog.buy and
/// Catalog.assemble, which keep it free of cycles and missing components.
type Catalog =
    private { Parts: Map<PartNumber, Entry> }

/// Looks for a path that leads from the components of a new entry for `part`
/// back to `part` itself, following the entries already in the catalog.
/// Returns the parts on the cycle, each once, starting with `part`.
let private findCycle (part: PartNumber) (components: (PartNumber * int) list) (parts: Map<PartNumber, Entry>) =
    // Every component of every entry in the catalog is itself in the catalog,
    // so a part that is not in the catalog yet cannot be reached from its own
    // new components: only replacing an existing entry can create a cycle.
    if Map.containsKey part parts then
        let visited = HashSet<PartNumber>()
        let mutable cycle = None

        // `path` holds the parts from the starting component down to the
        // parent of `node`, in reverse order.
        let rec search path node =
            if cycle.IsNone then
                if node = part then
                    cycle <- Some(part :: List.rev path)
                elif visited.Add node then
                    match Map.tryFind node parts with
                    | Some(Assembled comps) ->
                        for (child, _) in comps do
                            if cycle.IsNone then search (node :: path) child
                    | _ -> ()

        for (start, _) in components do
            if cycle.IsNone then search [] start

        cycle
    else
        None

/// Functions for building a catalog and asking what a part costs.
[<RequireQualifiedAccess>]
module Catalog =

    /// A catalog with no parts.
    let empty: Catalog = { Parts = Map.empty }

    /// Enters a part as bought for the given price, replacing any entry it
    /// already has. Fails with NegativePrice if the price is below zero.
    let buy (part: PartNumber) (price: decimal) (catalog: Catalog): Result<Catalog, CatalogError> =
        if price < 0m then
            Error NegativePrice
        else
            Ok { catalog with Parts = Map.add part (Bought price) catalog.Parts }

    /// Enters a part as assembled from the given components, replacing any
    /// entry it already has.
    let assemble (part: PartNumber) (components: (PartNumber * int) list) (catalog: Catalog): Result<Catalog, CatalogError> =
        match components with
        | [] -> Error NoComponents
        | _ ->
            match components |> List.tryFind (fun (_, quantity) -> quantity < 1) with
            | Some(bad, _) -> Error(InvalidQuantity bad)
            | None ->
                match
                    components
                    |> List.tryFind (fun (candidate, _) -> not (Map.containsKey candidate catalog.Parts))
                with
                | Some(missing, _) -> Error(UnknownPart missing)
                | None ->
                    match findCycle part components catalog.Parts with
                    | Some cycle -> Error(Cycle cycle)
                    | None -> Ok { catalog with Parts = Map.add part (Assembled components) catalog.Parts }

    /// The cost of a part: its price if bought, otherwise the sum over its
    /// components of quantity times cost. None if the part is not in the
    /// catalog. Every part is costed at most once per call.
    let cost (part: PartNumber) (catalog: Catalog): decimal option =
        match Map.tryFind part catalog.Parts with
        | None -> None
        | Some _ ->
            let memoized = Dictionary<PartNumber, decimal>()

            let rec compute current =
                match memoized.TryGetValue current with
                | true, known -> known
                | false, _ ->
                    let value =
                        match Map.find current catalog.Parts with
                        | Bought price -> price
                        | Assembled comps ->
                            (0m, comps)
                            ||> List.fold (fun total (child, quantity) -> total + decimal quantity * compute child)

                    memoized[current] <- value
                    value

            Some(compute part)
