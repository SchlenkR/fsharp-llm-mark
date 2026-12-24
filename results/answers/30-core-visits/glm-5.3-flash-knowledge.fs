module Solution

open Given
open System
open System.Collections.Generic

let visits (gap: int) (events: Event seq) : Visit seq =
    seq {
        use enumerator = events.GetEnumerator()

        let openVisits = Dictionary<string, int * int * string list>()

        let endVisit user (first, last, pages) =
            { User = user
              First = first
              Last = last
              Pages = List.rev pages }

        // End every open visit that a event at time t shows has expired.
        let expire t : Visit list =
            let expired = ResizeArray<string * int * int * string list>()
            for KeyValue(user, span) in openVisits do
                let (_, last, _) = span
                if t - last > gap then expired.Add((user, span))
            if expired.Count = 0 then [] else
            let mutable ended = []
            for user, span in expired do
                openVisits.Remove(user) |> ignore
                ended <- endVisit user span :: ended
            ended |> List.sortBy (fun v -> v.First, v.User)

        let mutable running = true
        while running && enumerator.MoveNext() do
            let ev = enumerator.Current
            yield! expire ev.At
            match openVisits.TryGetValue ev.User with
            | true, (first, _, pages) ->
                openVisits.[ev.User] <- (first, ev.At, ev.Page :: pages)
            | false, _ ->
                openVisits.[ev.User] <- (ev.At, ev.At, [ ev.Page ])

        // End of input: all open visits end.
        if running then
            let remaining =
                [ for KeyValue(user, span) in openVisits -> endVisit user span ]
                |> List.sortBy (fun v -> v.First, v.User)
            yield! remaining
    }
