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

let visits (gap: int) (events: seq<Event>) : seq<Visit> =
    seq {
        use input = events.GetEnumerator()
        let openVisits = Dictionary<string, OpenVisit>(StringComparer.Ordinal)
        let mutable ready: Visit list = []
        let mutable inputEnded = false

        let toVisit (state: OpenVisit) =
            { User = state.User
              First = state.First
              Last = state.Last
              Pages = List.rev state.PagesRev }

        let compareVisits (left: Visit) (right: Visit) =
            let byFirst = compare left.First right.First
            if byFirst <> 0 then
                byFirst
            else
                StringComparer.Ordinal.Compare(left.User, right.User)

        while not inputEnded || not ready.IsEmpty do
            if ready.IsEmpty then
                if input.MoveNext() then
                    let current = input.Current
                    let ended = ResizeArray<OpenVisit>()

                    for state in openVisits.Values do
                        if int64 current.At - int64 state.Last > int64 gap then
                            ended.Add(state)

                    for state in ended do
                        openVisits.Remove(state.User) |> ignore

                    match openVisits.TryGetValue(current.User) with
                    | true, state ->
                        state.Last <- current.At
                        state.PagesRev <- current.Page :: state.PagesRev
                    | _ ->
                        openVisits.Add(current.User,
                            { User = current.User
                              First = current.At
                              Last = current.At
                              PagesRev = [ current.Page ] })

                    ready <-
                        ended
                        |> Seq.map toVisit
                        |> Seq.sortWith compareVisits
                        |> List.ofSeq
                else
                    inputEnded <- true
                    ready <-
                        openVisits.Values
                        |> Seq.map toVisit
                        |> Seq.sortWith compareVisits
                        |> List.ofSeq
                    openVisits.Clear()

            match ready with
            | [] -> ()
            | visit :: rest ->
                ready <- rest
                yield visit
    }
