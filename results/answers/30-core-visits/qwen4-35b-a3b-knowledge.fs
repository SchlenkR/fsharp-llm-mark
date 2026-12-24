module Solution

open System.Collections.Generic
open Given

type private OpenVisit =
    { User: string
      First: int
      Last: int
      PagesReversed: string list }

let private finish (openVisit: OpenVisit) : Visit =
    { User = openVisit.User
      First = openVisit.First
      Last = openVisit.Last
      Pages = List.rev openVisit.PagesReversed }

let private compareByStartThenUser (x: OpenVisit) (y: OpenVisit) =
    match compare x.First y.First with
    | 0 -> compare x.User y.User
    | ordering -> ordering

/// Groups a sequence of events, ordered by time, into per-user visits.
/// A break of more than `gap` seconds between two events of the same user
/// starts a new visit. Visits are produced as soon as they have ended,
/// the remaining open visits are produced when the input is exhausted.
let visits (gap: int) (events: seq<Event>) : seq<Visit> =
    seq {
        use enumerator = events.GetEnumerator()
        let openVisits = Dictionary<string, OpenVisit>()

        while enumerator.MoveNext() do
            let ev = enumerator.Current
            let user = ev.User

            match openVisits.TryGetValue(user) with
            | true, current when ev.At - current.Last > gap ->
                openVisits.Remove(user) |> ignore
                yield finish current
                openVisits.[user] <-
                    { User = user
                      First = ev.At
                      Last = ev.At
                      PagesReversed = [ ev.Page ] }
            | true, current ->
                openVisits.[user] <-
                    { current with
                          Last = ev.At
                          PagesReversed = ev.Page :: current.PagesReversed }
            | _ ->
                openVisits.[user] <-
                    { User = user
                      First = ev.At
                      Last = ev.At
                      PagesReversed = [ ev.Page ] }

        yield!
            openVisits.Values
            |> Seq.sortWith compareByStartThenUser
            |> Seq.map finish
    }
