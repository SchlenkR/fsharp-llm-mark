module Solution

open Given

type private OpenVisit = {
    User: string
    First: int
    Last: int
    PagesRev: string list
}

let private toVisit (ov: OpenVisit) : Visit =
    { User = ov.User; First = ov.First; Last = ov.Last; Pages = List.rev ov.PagesRev }

let private compareVisits (a: Visit) (b: Visit) : int =
    let c = compare a.First b.First
    if c <> 0 then c
    else System.String.CompareOrdinal(a.User, b.User)

let visits (gap: int) (events: seq<Event>) : seq<Visit> =
    seq {
        use enumerator = events.GetEnumerator()
        let openVisits = System.Collections.Generic.Dictionary<string, OpenVisit>(System.StringComparer.Ordinal)
        let mutable pendingEvent : Event option = None
        let mutable pendingVisits : Visit list = []
        let mutable finished = false

        while not finished do
            match pendingVisits with
            | v :: rest ->
                pendingVisits <- rest
                yield v
            | [] ->
                match pendingEvent with
                | Some ev ->
                    if openVisits.ContainsKey(ev.User) then
                        let ov = openVisits.[ev.User]
                        openVisits.[ev.User] <-
                            { ov with Last = ev.At; PagesRev = ev.Page :: ov.PagesRev }
                    else
                        openVisits.[ev.User] <-
                            { User = ev.User; First = ev.At; Last = ev.At; PagesRev = [ev.Page] }
                    pendingEvent <- None
                | None ->
                    if enumerator.MoveNext() then
                        let ev = enumerator.Current
                        let ended = ResizeArray<OpenVisit>()
                        let keysToRemove = ResizeArray<string>()
                        for kv in openVisits do
                            if ev.At - kv.Value.Last > gap then
                                ended.Add(kv.Value)
                                keysToRemove.Add(kv.Key)
                        for k in keysToRemove do
                            openVisits.Remove(k) |> ignore
                        let endedVisits =
                            ended
                            |> Seq.map toVisit
                            |> Seq.sortWith compareVisits
                            |> List.ofSeq
                        pendingVisits <- endedVisits
                        pendingEvent <- Some ev
                    else
                        let endedVisits =
                            openVisits.Values
                            |> Seq.map toVisit
                            |> Seq.sortWith compareVisits
                            |> List.ofSeq
                        openVisits.Clear()
                        for v in endedVisits do
                            yield v
                        finished <- true
    }
