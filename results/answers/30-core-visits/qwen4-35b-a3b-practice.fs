module Solution

open Given
open System
open System.Collections.Generic

// Groups events into visits. `gap` is the maximum number of seconds allowed
// between two successive events of the same user. The result is lazy: each
// enumeration reads the input once from the start, stops reading as soon as
// the requested visit has ended, and disposes the input enumerator when the
// caller stops early. Finished visits are dropped immediately.
let visits (gap: int) (events: seq<Event>) : seq<Visit> =
    seq {
        // One entry per user with an open visit: (first, last, pages reversed).
        let openVisits = Dictionary<string, int * int * string list>()
        // Visits that have ended and still have to be handed out.
        let pending = ResizeArray<Visit>()

        let emitSorted () =
            seq {
                if pending.Count > 0 then
                    let arr = pending.ToArray()
                    Array.sortInPlaceWith (fun a b ->
                        let c = compare a.First b.First
                        if c <> 0 then c else String.CompareOrdinal(a.User, b.User)) arr
                    pending.Clear()
                    yield! arr
            }

        for e in events do
            let t = e.At
            // Every open visit whose last event lies more than `gap` seconds
            // behind this event has ended.
            let endedKeys = ResizeArray<string>()
            for kv in openVisits do
                let (_, last, _) = kv.Value
                if t - last > gap then endedKeys.Add(kv.Key)
            for u in endedKeys do
                let (first, last, revPages) = openVisits.[u]
                openVisits.Remove(u) |> ignore
                pending.Add { User = u; First = first; Last = last; Pages = List.rev revPages }
            // Extend the user's open visit, or start a new one.
            match openVisits.TryGetValue e.User with
            | (true, (first, _, revPages)) ->
                openVisits.[e.User] <- (first, t, e.Page :: revPages)
            | _ ->
                openVisits.Add(e.User, (t, t, [ e.Page ]))
            yield! emitSorted ()

        // At the end of the input all open visits end.
        for kv in openVisits do
            let (first, last, revPages) = kv.Value
            pending.Add { User = kv.Key; First = first; Last = last; Pages = List.rev revPages }
        yield! emitSorted ()
    }
