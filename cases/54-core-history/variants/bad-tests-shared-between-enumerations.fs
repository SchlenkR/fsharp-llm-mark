module Solution

open Given

let private extend (event: Event) visit =
    match visit with
    | Some visit -> { visit with Last = event.At; Pages = event.Page :: visit.Pages }
    | None -> { User = event.User; First = event.At; Last = event.At; Pages = [event.Page] }

let private close visits =
    visits
    |> List.map (fun visit -> { visit with Pages = List.rev visit.Pages })
    |> List.sortWith (fun a b -> compare (a.First, a.User) (b.First, b.User))

let private step gap running event =
    match event with
    | None -> Map.empty, close (List.ofSeq (Map.values running))
    | Some event ->
        let ended, running = running |> Map.partition (fun _ visit -> int64 event.At - int64 visit.Last > int64 gap)
        Map.change event.User (extend event >> Some) running, close (List.ofSeq (Map.values ended))

let visits gap events =
    let state = ref (Map.empty: Map<string, Visit>)

    let step (_, _) event =
        let running = state.Value

        let next, ended =
            step gap running event

        state.Value <- next
        next, ended

    seq {
        state.Value <- Map.empty

        yield!
            Seq.append (Seq.map Some events) (Seq.singleton None)
            |> Seq.scan step (Map.empty, [])
            |> Seq.collect snd
    }
