module Solution

open Given
open System.Collections.Generic

type Entry =
    private
    | Bought of decimal
    | Assembled of (PartNumber * int) list

type Catalog =
    private
    | PrivateCatalog of Map<PartNumber, Entry>

module Catalog =

    let private aggregateComponents (components: (PartNumber * int) list) : (PartNumber * int) list =
        let mutable totals = Map.empty<PartNumber, int>
        let mutable orderRev : PartNumber list = []
        for (p, qty) in components do
            match Map.tryFind p totals with
            | Some existing -> totals <- Map.add p (existing + qty) totals
            | None ->
                totals <- Map.add p qty totals
                orderRev <- p :: orderRev
        List.rev orderRev |> List.map (fun p -> (p, Map.find p totals))

    let private findCycle (target: PartNumber) (components: (PartNumber * int) list) (entries: Map<PartNumber, Entry>) : PartNumber list option =
        let visited = HashSet<PartNumber>()
        let parent = Dictionary<PartNumber, PartNumber>()
        let stack = Stack<PartNumber>()
        for i = components.Length - 1 downto 0 do
            stack.Push(components.[i] |> fst)
        let mutable found = false
        while not found && stack.Count > 0 do
            let current = stack.Pop()
            if visited.Contains(current) then
                ()
            else
                visited.Add(current) |> ignore
                if current = target then
                    found <- true
                else
                    match Map.tryFind current entries with
                    | Some (Assembled comps) ->
                        for i = comps.Length - 1 downto 0 do
                            let child = comps.[i] |> fst
                            if not (visited.Contains(child)) && not (parent.ContainsKey(child)) then
                                parent.[child] <- current
                                stack.Push(child)
                    | _ -> ()
        if not found then
            None
        else
            let mutable fullPath = [ target ]
            let mutable cur = target
            while parent.ContainsKey(cur) do
                cur <- parent.[cur]
                fullPath <- cur :: fullPath
            Some (target :: List.take (List.length fullPath - 1) fullPath)

    let empty : Catalog = PrivateCatalog Map.empty

    let buy (part: PartNumber) (price: decimal) (catalog: Catalog) : Result<Catalog, CatalogError> =
        if price < 0m then
            Error NegativePrice
        else
            match catalog with
            | PrivateCatalog entries -> Ok (PrivateCatalog (Map.add part (Bought price) entries))

    let cost (part: PartNumber) (catalog: Catalog) : decimal option =
        match catalog with
        | PrivateCatalog entries ->
            if not (Map.containsKey part entries) then
                None
            else
                let memo = Dictionary<PartNumber, decimal option>()
                let stack = Stack<PartNumber * bool>()
                stack.Push((part, false))
                while stack.Count > 0 do
                    let (current, isExit) = stack.Pop()
                    if isExit then
                        match Map.tryFind current entries with
                        | Some (Assembled components) ->
                            let mutable total = 0m
                            let mutable allKnown = true
                            for (comp, qty) in components do
                                match memo.TryGetValue(comp) with
                                | true, Some compCost -> total <- total + decimal qty * compCost
                                | _ -> allKnown <- false
                            memo.[current] <- if allKnown then Some total else None
                        | Some (Bought price) -> memo.[current] <- Some price
                        | None -> memo.[current] <- None
                    else if memo.ContainsKey(current) then
                        ()
                    else
                        match Map.tryFind current entries with
                        | None -> memo.[current] <- None
                        | Some (Bought price) -> memo.[current] <- Some price
                        | Some (Assembled components) ->
                            stack.Push((current, true))
                            for i = components.Length - 1 downto 0 do
                                let (comp, _) = components.[i]
                                if not (memo.ContainsKey(comp)) then
                                    stack.Push((comp, false))
                match memo.TryGetValue(part) with
                | true, value -> value
                | _ -> None

    let assemble (part: PartNumber) (components: (PartNumber * int) list) (catalog: Catalog) : Result<Catalog, CatalogError> =
        if List.isEmpty components then
            Error NoComponents
        else
            match List.tryFind (fun (_, qty) -> qty < 1) components with
            | Some (badPart, _) -> Error (InvalidQuantity badPart)
            | None ->
                match catalog with
                | PrivateCatalog entries ->
                    match List.tryFind (fun (comp, _) -> not (Map.containsKey comp entries)) components with
                    | Some (unknownPart, _) -> Error (UnknownPart unknownPart)
                    | None ->
                        match findCycle part components entries with
                        | Some cycle -> Error (Cycle cycle)
                        | None -> Ok (PrivateCatalog (Map.add part (Assembled (aggregateComponents components)) entries))
