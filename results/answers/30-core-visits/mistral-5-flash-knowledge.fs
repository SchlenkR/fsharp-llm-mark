module Solution

open System
open System.Collections.Generic
open Given

type private OpenVisit = {
    User: string
    First: int
    mutable Last: int
    mutable PagesRev: string list
}

let private compareOpenVisits (a: OpenVisit) (b: OpenVisit) =
    let byFirst = compare a.First b.First
    if byFirst <> 0 then byFirst
    else StringComparer.Ordinal.Compare(a.User, b.User)

let private completeVisit (state: OpenVisit) : Visit =
    { User = state.User
      First = state.First
      Last = state.Last
      Pages = List.rev state.PagesRev }

let visits (gap: int) (events: seq<Event>) : seq<Visit> =
    seq {
        use input = events.GetEnumerator()
        let openVisits = Dictionary<string, OpenVisit>()

        while input.MoveNext() do
            let current = input.Current
            let ending = ResizeArray<OpenVisit>()

            for pair in openVisits do
                let state = pair.Value
                if int64 current.At - int64 state.Last > int64 gap then
                    ending.Add(state)

            let orderedEnding =
                ending
                |> Seq.sortWith compareOpenVisits
                |> Seq.toList

            for state in orderedEnding do
                openVisits.Remove(state.User) |> ignore

            for state in orderedEnding do
                yield completeVisit state

            match openVisits.TryGetValue(current.User) with
            | true, state ->
                state.Last <- current.At
                state.PagesRev <- current.Page :: state.PagesRev
            | false, _ ->
                openVisits.Add(
                    current.User,
                    { User = current.User
                      First = current.At
                      Last = current.At
                      PagesRev = [ current.Page ] }
                )

        for state in openVisits.Values |> Seq.sortWith compareOpenVisits do
            yield completeVisit state
    }
