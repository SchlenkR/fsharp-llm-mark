module Solution

open Given
open System.Collections.Generic

type private PendingVisit = {
    User: string
    First: int
    Last: int
    ReversedPages: string list
}

let private byEndOrder (left: PendingVisit) (right: PendingVisit) =
    let byFirst = compare left.First right.First
    if byFirst <> 0 then
        byFirst
    else
        System.String.CompareOrdinal(left.User, right.User)

let private finish (pending: PendingVisit) : Visit = {
    User = pending.User
    First = pending.First
    Last = pending.Last
    Pages = List.rev pending.ReversedPages
}

let visits (gap: int) (events: seq<Event>) : seq<Visit> =
    let gap = int64 gap
    seq {
        use input = events.GetEnumerator()
        let openVisits = Dictionary<string, PendingVisit>()

        while input.MoveNext() do
            let currentEvent = input.Current
            let currentTime = int64 currentEvent.At

            let ended =
                openVisits.Values
                |> Seq.filter (fun pending ->
                    currentTime - int64 pending.Last > gap)
                |> Seq.toList
                |> List.sortWith byEndOrder

            for pending in ended do
                openVisits.Remove(pending.User) |> ignore

            let mutable existing = Unchecked.defaultof<PendingVisit>
            if openVisits.TryGetValue(currentEvent.User, &existing) then
                openVisits.[currentEvent.User] <- {
                    existing with
                        Last = currentEvent.At
                        ReversedPages = currentEvent.Page :: existing.ReversedPages
                }
            else
                openVisits.[currentEvent.User] <- {
                    User = currentEvent.User
                    First = currentEvent.At
                    Last = currentEvent.At
                    ReversedPages = [currentEvent.Page]
                }

            for pending in ended do
                yield finish pending

        openVisits.Values
        |> Seq.toList
        |> List.sortWith byEndOrder
        |> List.iter (finish >> Seq.singleton >> ignore)

        for pending in openVisits.Values do
            ()
    }
