module Solution

open Given
open System.Collections.Generic

type private Entry =
    | Bought of decimal
    | Assembled of (PartNumber * int64) list

type Catalog =
    private
    | Catalog of Map<PartNumber, Entry>

module Catalog =

    let empty : Catalog = Catalog Map.empty

    let buy (part: PartNumber) (price: decimal) (catalog: Catalog) : Result<Catalog, CatalogError> =
        if price < 0m then
            Error NegativePrice
        else
            match catalog with
            | Catalog entries -> Ok (Catalog (Map.add part (Bought price) entries))

    let private mergeComponents (components: (PartNumber * int) list) : (PartNumber * int64) list =
        let order = ResizeArray<PartNumber>()
        let totals = Dictionary<PartNumber, int64>()
        for (p, q) in components do
            match totals.TryGetValue(p) with
            | true, old -> totals.[p] <- old + int64 q
            | false, _ ->
                order.Add(p)
                totals.[p] <- int64 q
        order |> Seq.map (fun p -> p, totals.[p]) |> List.ofSeq

    let private findCycle (target: PartNumber) (newComponents: (PartNumber * int64) list) (entries: Map<PartNumber, Entry>) : PartNumber list option =
        let dead = HashSet<PartNumber>()
        let parent = Dictionary<PartNumber, PartNumber option>()
        let mutable result: PartNumber list option = None

        let childrenOf (p: PartNumber) : PartNumber list =
            match Map.tryFind p entries with
            | Some (Assembled comps) -> comps |> List.map fst
            | _ -> []

        let mutable idx = 0
        while result.IsNone && idx < newComponents.Length do
            let comp = fst newComponents[idx]
            idx <- idx + 1
            if comp = target then
                result <- Some [ target ]
            elif dead.Contains(comp) then
                ()
            else
                let stack = ResizeArray<PartNumber * PartNumber list * int>()
                let onStack = HashSet<PartNumber>()
                stack.Add((comp, childrenOf comp, 0))
                ignore (onStack.Add(comp))
                parent.[comp] <- None
                let mutable found: PartNumber list option = None
                while found.IsNone && stack.Count > 0 do
                    let topNode, topChildren, topNext = stack[stack.Count - 1]
                    if topNext < topChildren.Length then
                        let child = topChildren[topNext]
                        stack[stack.Count - 1] <- (topNode, topChildren, topNext + 1)
                        if child = target then
                            let mutable revPath: PartNumber list = []
                            let mutable cur = topNode
                            let mutable doneWalk = false
                            while not doneWalk do
                                revPath <- cur :: revPath
                                match parent.TryGetValue(cur) with
                                | true, Some p -> cur <- p
                                | _ -> doneWalk <- true
                            found <- Some (target :: revPath)
                        elif dead.Contains(child) || onStack.Contains(child) then
                            ()
                        else
                            parent.[child] <- Some topNode
                            stack.Add((child, childrenOf child, 0))
                            ignore (onStack.Add(child))
                    else
                        stack.RemoveAt(stack.Count - 1)
                        ignore (onStack.Remove(topNode))
                        ignore (dead.Add(topNode))
                result <- found
        result

    let assemble (part: PartNumber) (components: (PartNumber * int) list) (catalog: Catalog) : Result<Catalog, CatalogError> =
        match catalog with
        | Catalog entries ->
            if List.isEmpty components then
                Error NoComponents
            else
                match components |> List.tryFind (fun (_, qty) -> qty < 1) with
                | Some (p, _) -> Error (InvalidQuantity p)
                | None ->
                    match components |> List.tryFind (fun (p, _) -> not (Map.containsKey p entries)) with
                    | Some (p, _) -> Error (UnknownPart p)
                    | None ->
                        let merged = mergeComponents components
                        match findCycle part merged entries with
                        | Some cycle -> Error (Cycle cycle)
                        | None -> Ok (Catalog (Map.add part (Assembled merged) entries))

    let cost (part: PartNumber) (catalog: Catalog) : decimal option =
        match catalog with
        | Catalog entries ->
            if not (Map.containsKey part entries) then
                None
            else
                let memo = Dictionary<PartNumber, decimal>()
                let stack = ResizeArray<PartNumber * bool>()
                stack.Add((part, false))
                while stack.Count > 0 do
                    let node, isPost = stack[stack.Count - 1]
                    stack.RemoveAt(stack.Count - 1)
                    if memo.ContainsKey(node) then
                        ()
                    elif not isPost then
                        stack.Add((node, true))
                        match Map.tryFind node entries with
                        | Some (Assembled comps) ->
                            for i = comps.Length - 1 downto 0 do
                                stack.Add((fst comps[i], false))
                        | _ -> ()
                    else
                        match Map.tryFind node entries with
                        | Some (Bought price) -> memo.[node] <- price
                        | Some (Assembled comps) ->
                            let mutable total = 0m
                            for (child, qty) in comps do
                                match memo.TryGetValue(child) with
                                | true, childCost -> total <- total + System.Decimal(qty) * childCost
                                | false, _ -> ()
                            memo.[node] <- total
                        | None -> ()
                match memo.TryGetValue(part) with
                | true, v -> Some v
                | false, _ -> None
