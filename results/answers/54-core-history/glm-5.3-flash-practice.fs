module Solution

open Given

/// A visit that has started but has not been given out yet.
/// The pages are kept in reverse order so that appending an event is cheap.
type private Pending =
    { First: int
      Last: int
      RevPages: string list }

/// Order for visits that end because of the same event: by First, then by User, ordinally.
let private endedOrder (u1: string, v1: Pending) (u2: string, v2: Pending) : int =
    let byFirst = compare v1.First v2.First
    if byFirst <> 0 then byFirst else System.String.CompareOrdinal(u1, u2)

/// Groups the events of a website into visits.
///
/// gap: the largest number of seconds that may lie between two successive
/// events of one user inside a visit.
/// events: the events, sorted by At, the users mixed.
///
/// The result is lazy: it reads no event before the caller asks for a visit,
/// none beyond the event that ends the visit, and it disposes the enumerator
/// of the input when the caller stops early. Every enumeration reads the
/// input once from the start and is independent of the others.
let visits (gap: int) (events: seq<Event>) : seq<Visit> =
    seq {
        // A fresh enumerator of the input for every enumeration of the result.
        // The use binding disposes it when the enumeration ends or is stopped early.
        use ie = events.GetEnumerator()

        // The visits that have started but not ended yet, at most one per user,
        // because the events of one user arrive in time order.
        let mutable openVisits = Map.empty<string, Pending>

        while ie.MoveNext() do
            let ev = ie.Current
            let now = ev.At

            // This event ends every open visit whose last event lies more than
            // gap seconds before it. Those visits are given out now, before any
            // later event is read.
            let ended =
                openVisits
                |> Map.toList
                |> List.filter (fun (_, v) -> now > v.Last + gap)
                |> List.sortWith endedOrder

            for (user, v) in ended do
                openVisits <- Map.remove user openVisits
                yield { User = user; First = v.First; Last = v.Last; Pages = List.rev v.RevPages }

            // The event itself continues the visit of its user, or begins a new one.
            // A visit of the same user that this event has just ended is already gone.
            openVisits <-
                match Map.tryFind ev.User openVisits with
                | Some v -> Map.add ev.User { v with Last = now; RevPages = ev.Page :: v.RevPages } openVisits
                | None -> Map.add ev.User { First = now; Last = now; RevPages = [ ev.Page ] } openVisits

        // The input is exhausted: all open visits end, ordered by First, then by User.
        for (user, v) in openVisits |> Map.toList |> List.sortWith endedOrder do
            yield { User = user; First = v.First; Last = v.Last; Pages = List.rev v.RevPages }
    }
