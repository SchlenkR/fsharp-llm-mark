module Solution

open System.Collections.Generic
open Given

type private Entry =
    | Bought of decimal
    | Assembled of (PartNumber * decimal) list

type Catalog = private { Entries: Map<PartNumber, Entry> }

[<CompilationRepresentation(CompilationRepresentationFlags.ModuleSuffix)>]
module Catalog =

    let empty : Catalog = { Entries = Map.empty }

    let buy (part: PartNumber) (price: decimal) (catalog: Catalog) : Result<Catalog, CatalogError> =
        if price < 0m then
            Error NegativePrice
        else
            Ok { catalog with Entries = Map.add part (Bought price) catalog.Entries }

    let private normalize (part: PartNumber) (components: (PartNumber * int) list) (catalog: Catalog)
        : Result<(PartNumber * decimal) list, CatalogError> =
        let rec checkQuantities remaining =
            match remaining with
            | [] -> Ok ()
            | (p, q) :: rest ->
                if q < 1 then Error (InvalidQuantity p)
                else checkQuantities rest

        match checkQuantities components with
        | Error err -> Error err
        | Ok () ->
            let totals = Dictionary<PartNumber, decimal>()
            let order = ResizeArray<PartNumber>()

            let rec addComponents remaining =
                match remaining with
                | [] ->
                    order
                    |> Seq.map (fun p -> p, totals.[p])
                    |> List.ofSeq
                    |> Ok
                | (p, q) :: rest ->
                    if p <> part && not (Map.containsKey p catalog.Entries) then
                        Error (UnknownPart p)
                    else
                        let quantity = decimal q

                        match totals.TryGetValue(p) with
                        | true, existing ->
                            totals.[p] <- existing + quantity
                            addComponents rest
                        | false, _ ->
                            totals.[p] <- quantity
                            order.Add(p)
                            addComponents rest

            addComponents components

    let private reachabilityTo (target: PartNumber) (roots: (PartNumber * decimal) list) (catalog: Catalog) =
        let reachable = Dictionary<PartNumber, bool>()
        let expanded = HashSet<PartNumber>()
        let stack = Stack<PartNumber * bool>()

        reachable.[target] <- true

        for (p, _) in roots do
            if not (reachable.ContainsKey p) then
                stack.Push((p, false))

        while stack.Count > 0 do
            let (p, exiting) = stack.Pop()

            if exiting then
                let reaches =
                    match Map.tryFind p catalog.Entries with
                    | Some (Assembled components) ->
                        components
                        |> List.exists (fun (child, _) ->
                            let found, value = reachable.TryGetValue(child)
                            found && value)
                    | _ -> false

                reachable.[p] <- reaches
            else
                if not (reachable.ContainsKey p) && expanded.Add(p) then
                    match Map.tryFind p catalog.Entries with
                    | Some (Assembled components) ->
                        stack.Push((p, true))

                        for (child, _) in components do
                            if not (reachable.ContainsKey child) && not (expanded.Contains child) then
                                stack.Push((child, false))
                    | _ ->
                        reachable.[p] <- false

        reachable

    let private findCycle (part: PartNumber) (components: (PartNumber * decimal) list) (catalog: Catalog)
        : PartNumber list option =
        if components |> List.exists (fun (p, _) -> p = part) then
            Some [ part ]
        else
            let reachable = reachabilityTo part components catalog

            let isReachable p =
                let found, value = reachable.TryGetValue(p)
                found && value

            let pickReachable comps =
                comps
                |> List.tryPick (fun (child, _) -> if isReachable child then Some child else None)

            match pickReachable components with
            | None -> None
            | Some firstChild ->
                let path = ResizeArray<PartNumber>()
                path.Add(part)
                path.Add(firstChild)

                let mutable current = firstChild
                let mutable closed = false

                while current <> part && not closed do
                    match Map.tryFind current catalog.Entries with
                    | Some (Assembled comps) ->
                        match pickReachable comps with
                        | Some child ->
                            if child = part then
                                closed <- true
                            else
                                path.Add(child)
                                current <- child
                        | None -> closed <- true
                    | _ -> closed <- true

                path |> Seq.toList |> Some

    let assemble (part: PartNumber) (components: (PartNumber * int) list) (catalog: Catalog)
        : Result<Catalog, CatalogError> =
        match normalize part components catalog with
        | Error err -> Error err
        | Ok normalized ->
            match findCycle part normalized catalog with
            | Some cycle -> Error (Cycle cycle)
            | None ->
                let entries = Map.add part (Assembled normalized) catalog.Entries
                Ok { catalog with Entries = entries }

    let cost (part: PartNumber) (catalog: Catalog) : decimal option =
        let entries = catalog.Entries
        let costs = Dictionary<PartNumber, decimal option>()
        let expanded = HashSet<PartNumber>()
        let stack = Stack<PartNumber * bool>()

        stack.Push((part, false))

        while stack.Count > 0 do
            let (p, exiting) = stack.Pop()

            if exiting then
                let value =
                    match Map.tryFind p entries with
                    | Some (Bought price) -> Some price
                    | Some (Assembled components) ->
                        components
                        |> List.fold
                            (fun acc (child, quantity) ->
                                match acc with
                                | None -> None
                                | Some total ->
                                    match costs.TryGetValue(child) with
                                    | true, Some childCost -> Some (total + quantity * childCost)
                                    | _ -> None)
                            (Some 0m)
                    | None -> None

                costs.[p] <- value
            else
                if not (costs.ContainsKey p) && expanded.Add(p) then
                    match Map.tryFind p entries with
                    | Some (Bought price) -> costs.[p] <- Some price
                    | Some (Assembled components) ->
                        stack.Push((p, true))

                        for (child, _) in components do
                            if not (costs.ContainsKey child) && not (expanded.Contains child) then
                                stack.Push((child, false))
                    | None -> costs.[p] <- None

        match costs.TryGetValue(part) with
        | true, result -> result
        | false, _ -> None
