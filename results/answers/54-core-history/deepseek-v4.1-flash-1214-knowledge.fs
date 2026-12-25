module Solution

open Given
open System.Collections.Generic

type private VisitState = {
    First: int
    Last: int
    PagesRev: string list
}

let private toVisit (user: string) (state: VisitState) : Visit =
    { User = user
      First = state.First
      Last = state.Last
      Pages = List.rev state.PagesRev }

let private sortVisits (items: (string * VisitState) list) : (string * VisitState) list =
    items
    |> List.sortWith (fun (u1, s1) (u2, s2) ->
        let c = compare s1.First s2.First
        if c <> 0 then c else System.String.CompareOrdinal(u1, u2))

let visits (gap: int) (events: seq<Event>) : seq<Visit> =
    seq {
        use e = events.GetEnumerator()
        let openVisits = Dictionary<string, VisitState>()
        let mutable current : Event option = None
        let mutable finished = false

        while not finished do
            match current with
            | None ->
                if e.MoveNext() then
                    current <- Some e.Current
                else
                    finished <- true
            | Some _ -> ()

            if not finished then
                let ev = current.Value

                let expired =
                    openVisits
                    |> Seq.choose (fun kv ->
                        if ev.At - kv.Value.Last > gap then
                            Some (kv.Key, kv.Value)
                        else
                            None)
                    |> Seq.toList

                if not expired.IsEmpty then
                    for (u, _) in expired do
                        openVisits.Remove(u) |> ignore

                    for (u, st) in sortVisits expired do
                        yield toVisit u st

                match openVisits.TryGetValue(ev.User) with
                | true, st ->
                    openVisits.[ev.User] <-
                        { st with
                            Last = ev.At
                            PagesRev = ev.Page :: st.PagesRev }
                | false, _ ->
                    openVisits.[ev.User] <-
                        { First = ev.At
                          Last = ev.At
                          PagesRev = [ ev.Page ] }

                current <- None

        let remaining =
            openVisits
            |> Seq.map (fun kv -> (kv.Key, kv.Value))
            |> Seq.toList
            |> sortVisits

        for (u, st) in remaining do
            yield toVisit u st
    }
