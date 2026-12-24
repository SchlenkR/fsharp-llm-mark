module Solution

open Given
open System.Collections.Generic

type private State = {
    First: int
    Last: int
    PagesRev: string list
}

let visits (gap: int) (events: seq<Event>) : seq<Visit> =
    seq {
        let openVisits = Dictionary<string, State>()
        let mutable enumerator: IEnumerator<Event> = null
        try
            enumerator <- events.GetEnumerator()
            let rec expireAndYield (currentAt: int) =
                let expired =
                    openVisits
                    |> Seq.filter (fun kv -> currentAt - kv.Value.Last > gap)
                    |> Seq.map (fun kv -> kv.Key, kv.Value)
                    |> Seq.sortWith (fun (u1, s1) (u2, s2) ->
                        let c = compare s1.First s2.First
                        if c <> 0 then c else System.String.CompareOrdinal(u1, u2))
                    |> List.ofSeq
                for user, state in expired do
                    openVisits.Remove(user) |> ignore
                expired
            while enumerator.MoveNext() do
                let ev = enumerator.Current
                let expired = expireAndYield ev.At
                match openVisits.TryGetValue(ev.User) with
                | true, state ->
                    openVisits.[ev.User] <- { state with Last = ev.At; PagesRev = ev.Page :: state.PagesRev }
                | false, _ ->
                    openVisits.[ev.User] <- { First = ev.At; Last = ev.At; PagesRev = [ ev.Page ] }
                for user, state in expired do
                    yield { User = user; First = state.First; Last = state.Last; Pages = List.rev state.PagesRev }
            let remaining =
                openVisits
                |> Seq.map (fun kv -> kv.Key, kv.Value)
                |> Seq.sortWith (fun (u1, s1) (u2, s2) ->
                    let c = compare s1.First s2.First
                    if c <> 0 then c else System.String.CompareOrdinal(u1, u2))
                |> List.ofSeq
            openVisits.Clear()
            for user, state in remaining do
                yield { User = user; First = state.First; Last = state.Last; Pages = List.rev state.PagesRev }
        finally
            if not (isNull enumerator) then
                enumerator.Dispose()
    }
