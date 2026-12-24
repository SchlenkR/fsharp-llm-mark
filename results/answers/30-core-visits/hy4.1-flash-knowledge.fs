module Solution

open System
open System.Collections.Generic
open Given

type private VisitState =
    { User: string
      First: int
      mutable Last: int
      mutable Deadline: int64
      mutable RevPages: string list }

let private finishedVisit (state: VisitState) : Visit =
    { User = state.User
      First = state.First
      Last = state.Last
      Pages = List.rev state.RevPages }

let private compareStates (a: VisitState) (b: VisitState) : int =
    let byFirst = a.First.CompareTo(b.First)
    if byFirst <> 0 then byFirst else String.CompareOrdinal(a.User, b.User)

type private DeadlineComparer() =
    interface IComparer<VisitState> with
        member _.Compare(a: VisitState, b: VisitState) : int =
            let byDeadline = a.Deadline.CompareTo(b.Deadline)
            if byDeadline <> 0 then byDeadline else String.CompareOrdinal(a.User, b.User)

let visits (gap: int) (events: seq<Event>) : seq<Visit> =
    let gap64 = int64 gap
    seq {
        use enumerator = events.GetEnumerator()
        let openVisits = Dictionary<string, VisitState>(StringComparer.Ordinal)
        let byDeadline = SortedSet<VisitState>(DeadlineComparer())

        let deadlineOf (at: int) : int64 = int64 at + gap64

        let flushExpired (at: int) : Visit list =
            let now = int64 at
            let expired =
                byDeadline
                |> Seq.takeWhile (fun state -> state.Deadline < now)
                |> Seq.toArray

            if expired.Length = 0 then
                []
            else
                let ended = ResizeArray<VisitState>(expired)
                for state in expired do
                    byDeadline.Remove(state) |> ignore
                    openVisits.Remove(state.User) |> ignore

                ended.Sort(System.Comparison<VisitState>(fun a b -> compareStates a b))
                let output = ResizeArray<Visit>(ended.Count)
                for state in ended do
                    output.Add(finishedVisit state)
                List.ofSeq output

        while enumerator.MoveNext() do
            let evt = enumerator.Current
            for visit in flushExpired evt.At do
                yield visit

            match openVisits.TryGetValue(evt.User) with
            | true, state ->
                byDeadline.Remove(state) |> ignore
                state.Last <- evt.At
                state.Deadline <- deadlineOf evt.At
                state.RevPages <- evt.Page :: state.RevPages
                byDeadline.Add(state) |> ignore
            | false, _ ->
                let state =
                    { User = evt.User
                      First = evt.At
                      Last = evt.At
                      Deadline = deadlineOf evt.At
                      RevPages = [ evt.Page ] }
                openVisits.Add(evt.User, state)
                byDeadline.Add(state) |> ignore

        let remaining = ResizeArray<VisitState>(openVisits.Values)
        remaining.Sort(System.Comparison<VisitState>(fun a b -> compareStates a b))
        byDeadline.Clear()
        openVisits.Clear()
        for state in remaining do
            yield finishedVisit state
    }
