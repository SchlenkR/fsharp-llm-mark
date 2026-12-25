module Solution

open System.Collections.Generic
open Given

/// One entry in the catalog: either a purchased price or the normalized
/// list of components (quantities for repeated components already summed).
type private Entry =
    | Bought of decimal
    | Assembled of (PartNumber * int) list

/// A parts catalog. Instances are immutable; every entry is acyclic and
/// every component of an assembled entry is present in the catalog.
type Catalog = private Catalog of Map<PartNumber, Entry>

module Catalog =

    /// Sums quantities of repeated parts, preserving first-occurrence order.
    let private normalize (components: (PartNumber * int) list) : (PartNumber * int) list =
        let quantities = Dictionary<PartNumber, int>()
        let order = ResizeArray<PartNumber>()
        for part, quantity in components do
            match quantities.TryGetValue part with
            | true, previous -> quantities[part] <- previous + quantity
            | false, _ ->
                quantities[part] <- quantity
                order.Add part
        [ for part in order -> part, quantities[part] ]

    /// The components of an existing entry (empty for a bought part).
    let private componentsOf entry =
        match entry with
        | Bought _ -> []
        | Assembled components -> components

    /// Returns Some cycle when entering `part` with `components` would create a cycle.
    /// The cycle starts with `part`, each part contains the next, and the last
    /// contains `part`. Because the existing catalog is acyclic, any new cycle
    /// must pass through `part`; searching backwards for `part` from its new
    /// components and memoizing nodes that cannot reach `part` visits each
    /// reachable part at most once.
    let private findCycle (entries: Map<PartNumber, Entry>) (part: PartNumber) (components: (PartNumber * int) list) : PartNumber list option =
        let childrenOf node =
            match Map.tryFind node entries with
            | Some entry -> componentsOf entry |> List.map fst
            | None -> []

        // Nodes from which `part` is known to be unreachable.
        let noPath = HashSet<PartNumber>()
        let path = ResizeArray<PartNumber>()
        let childrenStack = ResizeArray<PartNumber list>()
        let indexStack = ResizeArray<int>()

        let searchFrom root =
            if root = part then Some [ part ]
            elif noPath.Contains root then None
            else
                path.Clear()
                childrenStack.Clear()
                indexStack.Clear()
                path.Add root
                childrenStack.Add(childrenOf root)
                indexStack.Add 0
                let mutable found = None
                while found.IsNone && path.Count > 0 do
                    let top = path.Count - 1
                    let children = childrenStack[top]
                    let index = indexStack[top]
                    if index >= List.length children then
                        noPath.Add path[top] |> ignore
                        path.RemoveAt top
                        childrenStack.RemoveAt top
                        indexStack.RemoveAt top
                    else
                        indexStack[top] <- index + 1
                        let child = children[index]
                        if child = part then
                            found <- Some(part :: (path |> Seq.toList))
                        elif not (noPath.Contains child) then
                            path.Add child
                            childrenStack.Add(childrenOf child)
                            indexStack.Add 0
                found

        let mutable cycle = None
        let mutable i = 0
        let roots = components |> List.map fst
        while cycle.IsNone && i < List.length roots do
            cycle <- searchFrom roots[i]
            i <- i + 1
        cycle

    /// A catalog with no parts.
    let empty : Catalog = Catalog Map.empty

    /// Enters `part` as bought at `price`, replacing any previous entry.
    let buy (part: PartNumber) (price: decimal) (Catalog entries: Catalog) : Result<Catalog, CatalogError> =
        if price < 0m then Error NegativePrice
        else Ok(Catalog(Map.add part (Bought price) entries))

    /// Enters `part` as assembled from `components`, replacing any previous entry.
    let assemble (part: PartNumber) (components: (PartNumber * int) list) (Catalog entries: Catalog) : Result<Catalog, CatalogError> =
        if List.isEmpty components then Error NoComponents
        else
            match components |> List.tryFind (fun (_, quantity) -> quantity < 1) with
            | Some (badPart, _) -> Error(InvalidQuantity badPart)
            | None ->
                match components |> List.tryFind (fun (item, _) -> not (Map.containsKey item entries)) with
                | Some (unknown, _) -> Error(UnknownPart unknown)
                | None ->
                    let normalized = normalize components
                    match findCycle entries part normalized with
                    | Some cycle -> Error(Cycle cycle)
                    | None -> Ok(Catalog(Map.add part (Assembled normalized) entries))

    /// The cost of `part`, or None if it is not in the catalog.
    let cost (part: PartNumber) (Catalog entries: Catalog) : decimal option =
        match Map.tryFind part entries with
        | None -> None
        | Some _ ->
            let memo = Dictionary<PartNumber, decimal>()
            let stack = ResizeArray<PartNumber * bool>()
            stack.Add(part, false)
            while stack.Count > 0 do
                let node, expanded = stack[stack.Count - 1]
                stack.RemoveAt(stack.Count - 1)
                if not (memo.ContainsKey node) then
                    if expanded then
                        match Map.find node entries with
                        | Bought price -> memo[node] <- price
                        | Assembled components ->
                            let mutable total = 0m
                            for item, quantity in components do
                                total <- total + decimal quantity * memo[item]
                            memo[node] <- total
                    else
                        match Map.find node entries with
                        | Bought price -> memo[node] <- price
                        | Assembled components ->
                            stack.Add(node, true)
                            for item, _ in components do
                                if not (memo.ContainsKey item) then
                                    stack.Add(item, false)
            Some memo[part]
