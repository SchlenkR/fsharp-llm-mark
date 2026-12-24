module Solution

open System
open System.Collections.Generic
open Given

type private OpenVisit = {
    User: string
    First: int
    Last: int
    PagesRev: string list
}

let visits (gap: int) (events: seq<Event>) : seq<Visit> =
    seq {
        use enumerator = events.GetEnumerator()
        let openVisits = Dictionary<string, OpenVisit>(StringComparer.Ordinal)
        let mutable inputEnded = false
        let mutable running = true
        let mutable pending: Visit list = []

        let finish (v: OpenVisit) : Visit =
            { User = v.User
              First = v.First
              Last = v.Last
              Pages = List.rev v.PagesRev }

        let compareVisits (a: Visit) (b: Visit) =
            let byFirst = compare a.First b.First
            if byFirst <> 0 then byFirst
            else StringComparer.Ordinal.Compare(a.User, b.User)

        while running do
            match pending with
            | visit :: rest ->
                pending <- rest
                yield visit
            | [] when inputEnded ->
                if openVisits.Count = 0 then
                    running <- false
                else
                    pending <-
                        openVisits.Values
                        |> Seq.map finish
                        |> Seq.sortWith compareVisits
                        |> List.ofSeq
                    openVisits.Clear()
            | [] when enumerator.MoveNext() ->
                let e = enumerator.Current

                let ended =
                    openVisits.Values
                    |> Seq.filter (fun v -> int64 e.At - int64 v.Last > int64 gap)
                    |> Seq.map finish
                    |> Seq.sortWith compareVisits
                    |> List.ofSeq

                for visit in ended do
                    openVisits.Remove(visit.User) |> ignore

                match openVisits.TryGetValue(e.User) with
                | true, current ->
                    openVisits[e.User] <-
                        { current with
                            Last = e.At
                            PagesRev = e.Page :: current.PagesRev }
                | _ ->
                    openVisits.Add(
                        e.User,
                        { User = e.User
                          First = e.At
                          Last = e.At
                          PagesRev = [ e.Page ] })

                pending <- ended
            | [] ->
                inputEnded <- true
    }
