module Solution

open Given
open System.Collections.Generic

type Entry =
    private
    | Bought of decimal
    | Assembled of Map<PartNumber, decimal>

type Catalog = private { Entries: Map<PartNumber, Entry> }

module Catalog =
    let empty : Catalog = { Entries = Map.empty }

    let private combineComponents (components: (PartNumber * int) list) : Map<PartNumber, decimal> =
        components
        |> List.fold
            (fun acc (part, quantity) ->
                let q = decimal quantity
                match Map.tryFind part acc with
                | Some existing -> Map.add part (existing + q) acc
                | None -> Map.add part q acc)
            Map.empty

    let private entryComponents (entries: Map<PartNumber, Entry>) (part: PartNumber) : (PartNumber * decimal) list =
        match Map.tryFind part entries with
        | Some (Assembled components) -> components |> Map.toList
        | _ -> []

    let private findCycle
        (entries: Map<PartNumber, Entry>)
        (target: PartNumber)
        (targetComponents: Map<PartNumber, decimal>)
        : PartNumber list option =

        let state = Dictionary<PartNumber, int>()
        let parent = Dictionary<PartNumber, PartNumber>()

        let children (node: PartNumber) : (PartNumber * decimal) list =
            if node = target then
                targetComponents |> Map.toList
            else
                entryComponents entries node

        state.[target] <- 1

        let stack = Stack<PartNumber * (PartNumber * decimal) list>()
        stack.Push((target, children target))

        let mutable cycle = None

        while Option.isNone cycle && stack.Count > 0 do
            let (node, rest) = stack.Pop()

            match rest with
            | [] ->
                state.[node] <- 2
                parent.Remove(node) |> ignore

            | (next, _) :: tail ->
                stack.Push((node, tail))

                let mutable status = 0
                if state.TryGetValue(next, &status) then
                    if status = 1 then
                        let path = ResizeArray<PartNumber>()
                        let mutable current = node
                        let mutable keepGoing = true

                        while keepGoing do
                            path.Add(current)
                            if current = next then
                                keepGoing <- false
                            else
                                let mutable predecessor = Unchecked.defaultof<PartNumber>
                                if parent.TryGetValue(current, &predecessor) then
                                    current <- predecessor
                                else
                                    keepGoing <- false

                        path.Reverse()
                        cycle <- Some(List.ofSeq path)
                else
                    state.[next] <- 1
                    parent.[next] <- node
                    stack.Push((next, children next))

        cycle

    let buy (price: decimal) (part: PartNumber) (catalog: Catalog) : Result<Catalog, CatalogError> =
        if price < 0m then
            Error NegativePrice
        else
            Ok { catalog with Entries = Map.add part (Bought price) catalog.Entries }

    let assemble
        (components: (PartNumber * int) list)
        (part: PartNumber)
        (catalog: Catalog)
        : Result<Catalog, CatalogError> =

        match components with
        | [] -> Error NoComponents
        | _ ->
            let invalid =
                components
                |> List.tryPick (fun (component, quantity) ->
                    if quantity < 1 then Some(InvalidQuantity component) else None)

            match invalid with
            | Some error -> Error error
            | None ->
                let unknown =
                    components
                    |> List.tryPick (fun (component, _) ->
                        if component <> part && not (Map.containsKey component catalog.Entries) then
                            Some(UnknownPart component)
                        else
                            None)

                match unknown with
                | Some error -> Error error
                | None ->
                    let combined = combineComponents components

                    match findCycle catalog.Entries part combined with
                    | Some cycle -> Error(Cycle cycle)
                    | None -> Ok { catalog with Entries = Map.add part (Assembled combined) catalog.Entries }

    let cost (part: PartNumber) (catalog: Catalog) : decimal option =
        if not (Map.containsKey part catalog.Entries) then
            None
        else
            let cache = Dictionary<PartNumber, decimal>()
            let stack = Stack<PartNumber * decimal * (PartNumber * decimal) list * decimal>()
            stack.Push((part, 1m, entryComponents catalog.Entries part, 0m))

            while stack.Count > 0 do
                let (node, edgeQuantity, pending, accumulated) = stack.Pop()

                match pending with
                | [] ->
                    let value =
                        match Map.find node catalog.Entries with
                        | Bought price -> price
                        | Assembled _ -> accumulated

                    cache.[node] <- value

                    if stack.Count > 0 then
                        let (parentNode, parentEdgeQuantity, parentPending, parentAccumulated) = stack.Pop()
                        stack.Push((parentNode, parentEdgeQuantity, parentPending, parentAccumulated + edgeQuantity * value))

                | (child, childQuantity) :: tail ->
                    stack.Push((node, edgeQuantity, tail, accumulated))

                    let mutable cached = 0m
                    if cache.TryGetValue(child, &cached) then
                        let (currentNode, currentEdgeQuantity, currentPending, currentAccumulated) = stack.Pop()
                        stack.Push((currentNode, currentEdgeQuantity, currentPending, currentAccumulated + childQuantity * cached))
                    else
                        stack.Push((child, childQuantity, entryComponents catalog.Entries child, 0m))

            Some(cache.[part])
