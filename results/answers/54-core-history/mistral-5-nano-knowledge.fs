module Solution

open System
open System.Collections.Generic
open Given

type private OpenVisit =
    { User: string
      First: int
      Last: int
      PagesReversed: string list }

let private finishVisit (visit: OpenVisit) : Visit =
    { User = visit.User
      First = visit.First
      Last = visit.Last
      Pages = List.rev visit.PagesReversed }

let private compareOpenVisits (left: OpenVisit) (right: OpenVisit) =
    if left.First < right.First then -1
    elif left.First > right.First then 1
    else String.CompareOrdinal(left.User, right.User)

let visits (gap: int) (events: seq<Event>) : seq<Visit> =
    seq {
        let gap64 = int64 gap
        use input = events.GetEnumerator()
        let openVisits = Dictionary<string, OpenVisit>(StringComparer.Ordinal)

        while input.MoveNext() do
            let current = input.Current
            let ending =
                openVisits.Values
                |> Seq.filter (fun visit ->
                    (int64 current.At - int64 visit.Last) > gap64)
                |> Seq.toList
                |> List.sortWith compareOpenVisits

            for visit in ending do
                openVisits.Remove(visit.User) |> ignore

            match openVisits.TryGetValue(current.User) with
            | true, previous ->
                openVisits.[current.User] <-
                    { previous with
                        Last = current.At
                        PagesReversed = current.Page :: previous.PagesReversed }
            | false, _ ->
                openVisits.[current.User] <-
                    { User = current.User
                      First = current.At
                      Last = current.At
                      PagesReversed = [current.Page] }

            for visit in ending do
                yield finishVisit visit

        let remaining =
            openVisits.Values
            |> Seq.toList
            |> List.sortWith compareOpenVisits

        openVisits.Clear()
        for visit in remaining do
            yield finishVisit visit
    }
