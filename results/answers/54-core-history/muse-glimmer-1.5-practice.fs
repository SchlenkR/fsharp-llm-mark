module Solution

open System
open System.Collections.Generic
open Given

type OpenVisit =
    { User: string
      First: int
      mutable Last: int
      mutable PagesRev: string list }

let visits (gap: int) (events: seq<Event>) : seq<Visit> =
    seq {
        use en = events.GetEnumerator()
        let openVisits = Dictionary<string, OpenVisit>(StringComparer.Ordinal)
        let mutable pending: Visit list = []
        let mutable inputDone = false
        let mutable doneFlag = false

        let compareVisits (a: Visit) (b: Visit) =
            let c = compare a.First b.First
            if c <> 0 then c else String.CompareOrdinal(a.User, b.User)

        let toVisit (v: OpenVisit) : Visit =
            { User = v.User
              First = v.First
              Last = v.Last
              Pages = List.rev v.PagesRev }

        while not doneFlag do
            while List.isEmpty pending && not inputDone do
                if en.MoveNext() then
                    let ev = en.Current
                    let expiredKeys =
                        [ for kv in openVisits do
                            if (int64 ev.At - int64 kv.Value.Last) > int64 gap then
                                yield kv.Key ]
                    let expiredVisits =
                        expiredKeys
                        |> List.map (fun k -> toVisit openVisits.[k])
                        |> List.sortWith compareVisits
                    expiredKeys |> List.iter (fun k -> openVisits.Remove(k) |> ignore)
                    match openVisits.TryGetValue(ev.User) with
                    | true, existing ->
                        existing.Last <- ev.At
                        existing.PagesRev <- ev.Page :: existing.PagesRev
                    | false, _ ->
                        openVisits.[ev.User] <-
                            { User = ev.User
                              First = ev.At
                              Last = ev.At
                              PagesRev = [ ev.Page ] }
                    if not (List.isEmpty expiredVisits) then
                        pending <- expiredVisits
                else
                    inputDone <- true
                    if openVisits.Count > 0 then
                        let all =
                            [ for kv in openVisits -> toVisit kv.Value ]
                            |> List.sortWith compareVisits
                        openVisits.Clear()
                        pending <- all
            match pending with
            | head :: tail ->
                pending <- tail
                yield head
            | [] ->
                doneFlag <- true
    }
