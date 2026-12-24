module Solution

open Given

type private State =
    { First: int
      Last: int
      Pages: string list } // reversed

let visits (gap: int) (events: Event seq) : Visit seq =
    seq {
        use e = events.GetEnumerator()

        let rec loop (openVisits: Map<string, State>) =
            seq {
                if e.MoveNext() then
                    let ev = e.Current

                    let ended =
                        openVisits
                        |> Map.filter (fun _ s -> ev.At - s.Last > gap)
                        |> Map.toList
                        |> List.sortBy (fun (u, s) -> (s.First, u))

                    for u, s in ended do
                        yield { User = u; First = s.First; Last = s.Last; Pages = List.rev s.Pages }

                    let remaining =
                        openVisits
                        |> Map.filter (fun _ s -> ev.At - s.Last <= gap)

                    let next =
                        match Map.tryFind ev.User remaining with
                        | Some s ->
                            remaining
                            |> Map.add ev.User { s with Last = ev.At; Pages = ev.Page :: s.Pages }
                        | None ->
                            remaining
                            |> Map.add ev.User { First = ev.At; Last = ev.At; Pages = [ ev.Page ] }

                    yield! loop next
                else
                    for u, s in
                        openVisits
                        |> Map.toList
                        |> List.sortBy (fun (u, s) -> (s.First, u)) do
                        yield { User = u; First = s.First; Last = s.Last; Pages = List.rev s.Pages }
            }

        yield! loop Map.empty
    }
