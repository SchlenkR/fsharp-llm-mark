module Solution

open Given
open System
open System.Collections.Generic

type private OpenVisit = {
    User: string
    First: int
    Last: int
    PagesReversed: string list
}

let private finishVisit (visit: OpenVisit) : Visit =
    { User = visit.User
      First = visit.First
      Last = visit.Last
      Pages = List.rev visit.PagesReversed }

let private compareVisits (left: Visit) (right: Visit) =
    let byFirst = compare left.First right.First
    if byFirst <> 0 then byFirst
    else StringComparer.Ordinal.Compare(left.User, right.User)

let visits (gap: int) (events: seq<Event>) : seq<Visit> =
    seq {
        use input = events.GetEnumerator()
        let openVisits = Dictionary<string, OpenVisit>(StringComparer.Ordinal)
        let mutable inputEnded = false

        while not inputEnded do
            if input.MoveNext() then
                let current = input.Current
                let mutable ended = []
                let mutable endedUsers = []

                for pair in openVisits do
                    let visit = pair.Value
                    if int64 current.At - int64 visit.Last > int64 gap then
                        ended <- finishVisit visit :: ended
                        endedUsers <- pair.Key :: endedUsers

                for user in endedUsers do
                    openVisits.Remove(user) |> ignore

                match openVisits.TryGetValue(current.User) with
                | true, visit ->
                    openVisits[current.User] <-
                        { visit with
                            Last = current.At
                            PagesReversed = current.Page :: visit.PagesReversed }
                | _ ->
                    openVisits.Add(
                        current.User,
                        { User = current.User
                          First = current.At
                          Last = current.At
                          PagesReversed = [ current.Page ] }
                    )

                ended <- List.sortWith compareVisits ended
                for visit in ended do
                    yield visit
            else
                inputEnded <- true
                let finalVisits =
                    openVisits.Values
                    |> Seq.map finishVisit
                    |> Seq.toList
                    |> List.sortWith compareVisits
                openVisits.Clear()
                for visit in finalVisits do
                    yield visit
    }
