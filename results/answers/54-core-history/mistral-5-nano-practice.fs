module Solution

open Given
open System

type private OpenVisit =
    { User: string
      First: int
      Last: int
      PagesReversed: string list }

let private compareOpenVisits (a: OpenVisit) (b: OpenVisit) =
    if a.First < b.First then -1
    elif a.First > b.First then 1
    else StringComparer.Ordinal.Compare(a.User, b.User)

let private toVisit (state: OpenVisit) : Visit =
    { User = state.User
      First = state.First
      Last = state.Last
      Pages = List.rev state.PagesReversed }

let visits (gap: int) (events: seq<Event>) : seq<Visit> =
    seq {
        use input = events.GetEnumerator()
        let mutable openVisits : OpenVisit list = []
        let mutable pending : Visit list = []
        let mutable inputEnded = false

        let queueEnded (ended: OpenVisit list) =
            pending <-
                ended
                |> List.sortWith compareOpenVisits
                |> List.map toVisit

        let expire (at: int) =
            let ended, kept =
                openVisits
                |> List.partition (fun state ->
                    int64 at - int64 state.Last > int64 gap)
            openVisits <- kept
            queueEnded ended

        let addEvent (e: Event) =
            let index =
                openVisits
                |> List.tryFindIndex (fun state ->
                    StringComparer.Ordinal.Equals(state.User, e.User))
            match index with
            | Some i ->
                openVisits <-
                    openVisits
                    |> List.mapi (fun j state ->
                        if j = i then
                            { state with
                                Last = e.At
                                PagesReversed = e.Page :: state.PagesReversed }
                        else
                            state)
            | None ->
                let state =
                    { User = e.User
                      First = e.At
                      Last = e.At
                      PagesReversed = [ e.Page ] }
                openVisits <- state :: openVisits

        let queueOpenVisits () =
            let ended = openVisits |> List.sortWith compareOpenVisits
            openVisits <- []
            pending <- List.map toVisit ended

        while not inputEnded || not pending.IsEmpty do
            if not pending.IsEmpty then
                let current = pending.Head
                pending <- pending.Tail
                yield current
            elif not inputEnded then
                if input.MoveNext() then
                    let e = input.Current
                    expire e.At
                    addEvent e
                else
                    inputEnded <- true
                    queueOpenVisits ()
    }
