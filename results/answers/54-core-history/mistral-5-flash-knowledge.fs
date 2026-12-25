module Solution

open System
open System.Collections.Generic
open Given

type private OpenVisit =
    { User: string
      First: int
      mutable Last: int
      mutable PagesRev: string list }

let private toVisit (v: OpenVisit) : Visit =
    { User = v.User
      First = v.First
      Last = v.Last
      Pages = List.rev v.PagesRev }

let private compareVisits (a: Visit) (b: Visit) : int =
    let c = compare a.First b.First
    if c <> 0 then c
    else StringComparer.Ordinal.Compare(a.User, b.User)

let visits (gap: int) (events: seq<Event>) : seq<Visit> =
    seq {
        use input = events.GetEnumerator()
        let openVisits = Dictionary<string, OpenVisit>()
        let pending = Queue<Visit>()
        let mutable inputDone = false

        while not inputDone || pending.Count > 0 do
            if pending.Count > 0 then
                yield pending.Dequeue()
            else
                if input.MoveNext() then
                    let ev = input.Current
                    let ended = ResizeArray<Visit>()
                    let toRemove = ResizeArray<string>()

                    for kvp in openVisits do
                        let st = kvp.Value
                        if int64 ev.At - int64 st.Last > int64 gap then
                            ended.Add(toVisit st)
                            toRemove.Add(kvp.Key)

                    for key in toRemove do
                        openVisits.Remove(key) |> ignore

                    match openVisits.TryGetValue(ev.User) with
                    | true, st ->
                        st.Last <- ev.At
                        st.PagesRev <- ev.Page :: st.PagesRev
                    | false, _ ->
                        let nv =
                            { User = ev.User
                              First = ev.At
                              Last = ev.At
                              PagesRev = [ev.Page] }
                        openVisits.Add(ev.User, nv)

                    if ended.Count > 0 then
                        ended.Sort(Comparison<Visit>(compareVisits))
                        for v in ended do
                            pending.Enqueue(v)
                else
                    inputDone <- true
                    let ended = ResizeArray<Visit>()
                    for kvp in openVisits do
                        ended.Add(toVisit kvp.Value)
                    openVisits.Clear()
                    if ended.Count > 0 then
                        ended.Sort(Comparison<Visit>(compareVisits))
                        for v in ended do
                            pending.Enqueue(v)
    }
