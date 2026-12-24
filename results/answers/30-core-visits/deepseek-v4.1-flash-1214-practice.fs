module Solution

open Given

let visits (gap: int) (events: seq<Event>) : seq<Visit> =
    seq {
        let mutable openVisits : Map<string, int * int * string list> = Map.empty

        let compareVisits (u1: string, f1: int, _, _) (u2: string, f2: int, _, _) =
            let c = compare f1 f2
            if c <> 0 then c else System.String.CompareOrdinal(u1, u2)

        for e in events do
            let deadline = e.At - gap
            let ended =
                openVisits
                |> Map.toList
                |> List.choose (fun (u, (first, last, pages)) ->
                    if last < deadline then Some (u, first, last, pages) else None)
                |> List.sortWith compareVisits
            for (u, _, _, _) in ended do
                openVisits <- Map.remove u openVisits
            for (u, first, last, pages) in ended do
                yield { User = u; First = first; Last = last; Pages = List.rev pages }
            match Map.tryFind e.User openVisits with
            | Some (first, _, pages) ->
                openVisits <- Map.add e.User (first, e.At, e.Page :: pages) openVisits
            | None ->
                openVisits <- Map.add e.User (e.At, e.At, [ e.Page ]) openVisits

        let rest =
            openVisits
            |> Map.toList
            |> List.map (fun (u, (first, last, pages)) -> (u, first, last, pages))
            |> List.sortWith compareVisits
        for (u, first, last, pages) in rest do
            yield { User = u; First = first; Last = last; Pages = List.rev pages }
    }
