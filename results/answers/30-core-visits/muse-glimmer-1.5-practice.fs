module Solution

open System
open System.Collections.Generic
open Given

type private OpenVisit =
    { User: string
      First: int
      mutable Last: int
      mutable PagesRev: string list }

let visits (gap: int) (events: seq<Event>) : seq<Visit> =
    seq {
        use en = events.GetEnumerator()
        let openVisits = Dictionary<string, OpenVisit>()
        while en.MoveNext() do
            let ev = en.Current
            let expired =
                openVisits
                |> Seq.filter (fun kv -> ev.At - kv.Value.Last > gap)
                |> Seq.map (fun kv -> kv.Value)
                |> Seq.toList
            for kv in expired do
                openVisits.Remove(kv.User) |> ignore
            let expiredVisits =
                expired
                |> List.sortWith (fun a b ->
                    let c = compare a.First b.First
                    if c <> 0 then c else String.CompareOrdinal(a.User, b.User))
                |> List.map (fun o ->
                    { User = o.User; First = o.First; Last = o.Last; Pages = List.rev o.PagesRev })
            match openVisits.TryGetValue(ev.User) with
            | true, o ->
                o.Last <- ev.At
                o.PagesRev <- ev.Page :: o.PagesRev
            | _ ->
                openVisits.[ev.User] <-
                    { User = ev.User; First = ev.At; Last = ev.At; PagesRev = [ ev.Page ] }
            for v in expiredVisits do
                yield v
        let remaining =
            openVisits.Values
            |> Seq.toList
            |> List.sortWith (fun a b ->
                let c = compare a.First b.First
                if c <> 0 then c else String.CompareOrdinal(a.User, b.User))
            |> List.map (fun o ->
                { User = o.User; First = o.First; Last = o.Last; Pages = List.rev o.PagesRev })
        for v in remaining do
            yield v
    }
