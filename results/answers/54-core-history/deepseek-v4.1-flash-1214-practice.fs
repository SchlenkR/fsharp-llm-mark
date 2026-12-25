module Solution

open Given
open System
open System.Collections.Generic

type private VisitState(ev: Event) =
    let mutable last = ev.At
    let mutable pagesRev = [ ev.Page ]

    member _.User = ev.User
    member _.First = ev.At
    member _.Last = last

    member _.Add(ev: Event) =
        last <- ev.At
        pagesRev <- ev.Page :: pagesRev

    member _.ToVisit() =
        { User = ev.User
          First = ev.At
          Last = last
          Pages = List.rev pagesRev }

type private LastUserComparer() =
    interface IComparer<int * string> with
        member _.Compare((last1, user1), (last2, user2)) =
            let c = compare last1 last2
            if c <> 0 then c
            else String.CompareOrdinal(user1, user2)

let private compareVisits (a: Visit) (b: Visit) =
    if a.First < b.First then -1
    elif a.First > b.First then 1
    else String.CompareOrdinal(a.User, b.User)

let visits (gap: int) (events: seq<Event>) : seq<Visit> =
    seq {
        use e = events.GetEnumerator()
        let openVisits = Dictionary<string, VisitState>()
        let byLast = SortedSet<int * string>(LastUserComparer() :> IComparer<int * string>)
        let mutable finished = false

        while not finished do
            if e.MoveNext() then
                let ev = e.Current
                let t = ev.At
                let ended = ResizeArray<Visit>()

                let mutable more = true
                while more && byLast.Count > 0 do
                    let (last, user) = byLast.Min
                    if int64 t - int64 last > int64 gap then
                        byLast.Remove((last, user)) |> ignore
                        match openVisits.TryGetValue(user) with
                        | true, state ->
                            openVisits.Remove(user) |> ignore
                            ended.Add(state.ToVisit())
                        | _ -> ()
                    else
                        more <- false

                match openVisits.TryGetValue(ev.User) with
                | true, state ->
                    byLast.Remove((state.Last, ev.User)) |> ignore
                    state.Add(ev)
                    byLast.Add((state.Last, ev.User)) |> ignore
                | false, _ ->
                    let state = VisitState(ev)
                    openVisits.Add(ev.User, state)
                    byLast.Add((ev.At, ev.User)) |> ignore

                if ended.Count > 0 then
                    ended.Sort(Comparison<Visit>(fun a b -> compareVisits a b))
                    for v in ended do
                        yield v
                    ended.Clear()
            else
                finished <- true
                let all =
                    openVisits.Values
                    |> Seq.map (fun s -> s.ToVisit())
                    |> Seq.sortWith compareVisits
                    |> List.ofSeq
                openVisits.Clear()
                byLast.Clear()
                for v in all do
                    yield v
    }
