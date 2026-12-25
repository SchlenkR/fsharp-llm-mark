module Solution

open System
open Given

type private OpenVisit =
    { User: string;
      First: int;
      Last: int;
      Pages: string list }

let private closeVisit (openVisit: OpenVisit) : Visit =
    { User = openVisit.User;
      First = openVisit.First;
      Last = openVisit.Last;
      Pages = List.rev openVisit.Pages }

let private isEnded (gap: int) (at: int) (openVisit: OpenVisit) =
    int64 at - int64 openVisit.Last > int64 gap

let private orderVisits (left: Visit) (right: Visit) =
    match compare left.First right.First with
    | 0 -> StringComparer.Ordinal.Compare(left.User, right.User)
    | ordering -> ordering

let visits (gap: int) (events: seq<Event>) : seq<Visit> =
    seq {
        use enumerator = events.GetEnumerator()
        let openVisits = System.Collections.Generic.Dictionary<string, OpenVisit>(StringComparer.Ordinal)
        while enumerator.MoveNext() do
            let event = enumerator.Current
            let expired =
                openVisits
                |> Seq.toArray
                |> Array.filter (fun pair -> isEnded gap event.At pair.Value)
            if expired.Length > 0 then
                for pair in expired do
                    openVisits.Remove(pair.Key) |> ignore
                let closed = expired |> Array.map (fun pair -> closeVisit pair.Value)
                Array.sortInPlaceWith orderVisits closed
                for visit in closed do
                    yield visit
            match openVisits.TryGetValue event.User with
            | true, current ->
                let next = { current with Last = event.At; Pages = event.Page :: current.Pages }
                openVisits.[event.User] <- next
            | _ ->
                let next =
                    { User = event.User;
                      First = event.At;
                      Last = event.At;
                      Pages = [ event.Page ] }
                openVisits.[event.User] <- next
        let remaining = openVisits |> Seq.toArray |> Array.map (fun pair -> closeVisit pair.Value)
        openVisits.Clear()
        Array.sortInPlaceWith orderVisits remaining
        for visit in remaining do
            yield visit
    }
