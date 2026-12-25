module Solution

open Given

let private comparePair (a: string * (int * int * string list)) (b: string * (int * int * string list)) : int =
    let (userA, (firstA, _, _)) = a
    let (userB, (firstB, _, _)) = b
    if firstA <> firstB then compare firstA firstB else System.String.CompareOrdinal(userA, userB)

let private toVisit (pair: string * (int * int * string list)) : Visit =
    let (user, (first, last, pagesRev)) = pair
    { User = user; First = first; Last = last; Pages = List.rev pagesRev }

let visits (gap: int) (events: seq<Event>) : seq<Visit> =
    seq {
        use en = events.GetEnumerator()
        let openVisits = System.Collections.Generic.Dictionary<string, int * int * string list>()
        let mutable pending : Visit list = []
        let mutable finished = false
        while not finished || not (List.isEmpty pending) do
            if not (List.isEmpty pending) then
                let visit = List.head pending
                pending <- List.tail pending
                yield visit
            elif not finished then
                if en.MoveNext() then
                    let ev = en.Current
                    let expiredPairs =
                        openVisits
                        |> Seq.filter (fun kv -> let (_, last, _) = kv.Value in int64 ev.At - int64 last > int64 gap)
                        |> Seq.map (fun kv -> (kv.Key, kv.Value))
                        |> List.ofSeq
                        |> List.sortWith comparePair
                    List.iter (fun (user, _) -> openVisits.Remove(user) |> ignore) expiredPairs
                    pending <- List.map toVisit expiredPairs
                    match openVisits.TryGetValue(ev.User) with
                    | true, (first, _, pagesRev) -> openVisits.[ev.User] <- (first, ev.At, ev.Page :: pagesRev)
                    | false, _ -> openVisits.[ev.User] <- (ev.At, ev.At, [ ev.Page ])
                else
                    finished <- true
                    pending <-
                        openVisits
                        |> Seq.map (fun kv -> (kv.Key, kv.Value))
                        |> List.ofSeq
                        |> List.sortWith comparePair
                        |> List.map toVisit
            else
                ()
    }
