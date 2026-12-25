module Solution

open System.Collections.Generic
open Given

type Entry =
    | Bought of decimal
    | Assembled of (PartNumber * int) list

type Catalog = private { Entries: Dictionary<PartNumber, Entry> }

module Catalog =
    let empty = { Entries = Dictionary() }

    let buy part price catalog =
        if price < 0m then
            Error NegativePrice
        else
            catalog.Entries[part] <- Bought price
            Ok catalog

    let assemble part components catalog =
        if List.isEmpty components then
            Error NoComponents
        else
            catalog.Entries[part] <- Assembled components
            Ok catalog

    let rec cost part catalog =
        match catalog.Entries.TryGetValue part with
        | false, _ -> None
        | true, Bought price -> Some price
        | true, Assembled components -> components |> List.sumBy (fun (it, quantity) -> decimal quantity * Option.get (cost it catalog)) |> Some
