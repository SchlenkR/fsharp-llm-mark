module Solution

open System.Collections.Generic
open Given

type private Source =
    | Price of decimal
    | Components of Map<PartNumber, int>

[<Sealed>]
type Catalog private (sources: Map<PartNumber, Source>) =
    static let search (sources: Map<PartNumber, Source>) goal start =
        let seen = HashSet<PartNumber>()

        let rec follow trail part =
            if part = goal then
                Some (List.rev trail)
            elif not (seen.Add part) then
                None
            else
                match sources[part] with
                | Price _ -> None
                | Components components -> components.Keys |> Seq.tryPick (follow (part :: trail))

        start |> Seq.tryPick (follow [])

    static member empty = Catalog Map.empty

    static member buy price part (catalog: Catalog) =
        if price >= 0m then Ok (catalog.With(part, Price price)) else Error NegativePrice

    static member assemble (components: (PartNumber * int) list) part (catalog: Catalog) =
        let firstWhere rejected = components |> List.tryFind rejected |> Option.map fst

        if components.IsEmpty then
            Error NoComponents
        else
            match firstWhere (fun (_, quantity) -> quantity < 1), firstWhere (fst >> catalog.Has >> not) with
            | Some wrong, _ -> Error (InvalidQuantity wrong)
            | None, Some missing -> Error (UnknownPart missing)
            | None, None ->
                match components |> List.map fst |> search catalog.Sources part with
                | Some trail -> Error (Cycle (part :: trail))
                | None ->
                    let quantities = components |> List.groupBy fst |> List.map (fun (it, lines) -> it, List.sumBy snd lines)
                    Ok (catalog.With(part, Components (Map quantities)))

    static member cost part (catalog: Catalog) =
        let known = Dictionary<PartNumber, decimal>()

        let rec costOf it =
            match known.TryGetValue it with
            | true, cost -> cost
            | false, _ ->
                let cost =
                    match catalog.Sources[it] with
                    | Price price -> price
                    | Components components -> components |> Seq.sumBy (fun line -> decimal line.Value * costOf line.Key)

                known[it] <- cost
                cost

        if catalog.Has part then Some (costOf part) else None

    member private _.Sources = sources
    member private _.Has part = sources.ContainsKey part
    member private _.With(part, source) = Catalog (Map.add part source sources)
