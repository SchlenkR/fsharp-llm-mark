module Solution

open System
open Given

type private ActiveVisit =
    { User: string
      First: int
      Last: int
      ReversedPages: string list }

let private toVisit (state: ActiveVisit) : Visit =
    { User = state.User; First = state.First; Last = state.Last; Pages = List.rev state.ReversedPages }

let private hasExpired (gap: int) (now: int) (last: int) : bool =
    (int64 now) - (int64 last) > (int64 gap)

let private compareActive (a: ActiveVisit) (b: ActiveVisit) : int =
    let byFirst = compare a.First b.First
    if byFirst <> 0 then byFirst else String.CompareOrdinal(a.User, b.User)

let private sortActive (items: ResizeArray<ActiveVisit>) : unit =
    items.Sort(System.Comparison<ActiveVisit>(fun a b -> compareActive a b))

let visits (gap: int) (events: seq<Event>) : seq<Visit> =
    seq {
        let enumerator = events.GetEnumerator()
        let mutable disposed = false
        let mutable active = Map.empty<string, ActiveVisit>
        let mutable expired = ResizeArray<ActiveVisit>()
        let mutable finalStates = ResizeArray<ActiveVisit>()

        try
            while enumerator.MoveNext() do
                let event = enumerator.Current
                expired <- ResizeArray<ActiveVisit>()
                let mutable remaining = Map.empty<string, ActiveVisit>

                for entry in active do
                    let state = entry.Value
                    if hasExpired gap event.At state.Last then
                        expired.Add(state)
                    else
                        remaining <- remaining.Add(entry.Key, state)

                let updated =
                    match Map.tryFind event.User remaining with
                    | Some state ->
                        remaining.Add(event.User, { state with Last = event.At; ReversedPages = event.Page :: state.ReversedPages })
                    | None ->
                        remaining.Add(event.User, { User = event.User; First = event.At; Last = event.At; ReversedPages = [ event.Page ] })

                active <- updated
                sortActive expired

                for state in expired do
                    yield toVisit state

                expired.Clear()

            disposed <- true
            enumerator.Dispose()

            for entry in active do
                finalStates.Add(entry.Value)

            sortActive finalStates

            for state in finalStates do
                yield toVisit state

            finalStates.Clear()
            active <- Map.empty
        finally
            expired.Clear()
            finalStates.Clear()
            active <- Map.empty
            if not disposed then
                disposed <- true
                enumerator.Dispose()
    }
