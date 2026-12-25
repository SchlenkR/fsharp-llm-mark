module Solution

open System
open System.Collections
open System.Collections.Generic
open Given

[<Struct>]
type private UserKey =
    { Name: string }

type private UserKeyComparer() =
    interface IEqualityComparer<UserKey> with
        member _.Equals(a, b) =
            String.Equals(a.Name, b.Name, StringComparison.Ordinal)

        member _.GetHashCode(a) =
            if isNull a.Name then 0
            else a.Name.GetHashCode(StringComparison.Ordinal)

type private OpenVisit =
    { User: string
      mutable First: int
      mutable Last: int
      mutable RevPages: string list }

let private compareVisits (a: Visit) (b: Visit) =
    let c = compare a.First b.First
    if c <> 0 then c else StringComparer.Ordinal.Compare(a.User, b.User)

type private VisitsEnumerator(gap: int, events: seq<Event>) =
    let openVisits = Dictionary<UserKey, OpenVisit>(UserKeyComparer())
    let ready = Queue<Visit>()
    let mutable input: IEnumerator<Event> = null
    let mutable current: Visit = Unchecked.defaultof<Visit>
    let mutable ended = false
    let mutable disposed = false

    member private this.EnsureInput() =
        if isNull input then
            input <- events.GetEnumerator()

    member private this.MakeVisit(o: OpenVisit) : Visit =
        { User = o.User
          First = o.First
          Last = o.Last
          Pages = List.rev o.RevPages }

    member private this.EnqueueSorted(visits: seq<OpenVisit>) =
        let sorted =
            visits
            |> Seq.map this.MakeVisit
            |> Seq.toArray
            |> Array.sortWith compareVisits

        for v in sorted do
            ready.Enqueue(v)

    member private this.ProcessEvent(ev: Event) =
        let limit = int64 ev.At - int64 gap
        let toRemove = ResizeArray<UserKey>()
        let expired = ResizeArray<OpenVisit>()

        for kv in openVisits do
            if int64 kv.Value.Last < limit then
                toRemove.Add(kv.Key)
                expired.Add(kv.Value)

        for key in toRemove do
            openVisits.Remove(key) |> ignore

        if expired.Count > 0 then
            this.EnqueueSorted(expired)

        let key = { Name = ev.User }
        let visit =
            match openVisits.TryGetValue(key) with
            | true, existing -> existing
            | _ ->
                let created =
                    { User = ev.User
                      First = ev.At
                      Last = ev.At
                      RevPages = [] }
                openVisits.Add(key, created)
                created

        visit.Last <- ev.At
        visit.RevPages <- ev.Page :: visit.RevPages

    member private this.FlushOpen() =
        if openVisits.Count > 0 then
            this.EnqueueSorted(openVisits.Values)
            openVisits.Clear()

    member private this.DisposeInput() =
        if not (isNull input) then
            input.Dispose()
            input <- null

    member private this.Advance() =
        if disposed then
            false
        else
            let rec step () =
                if ready.Count > 0 then
                    current <- ready.Dequeue()
                    true
                elif ended then
                    current <- Unchecked.defaultof<Visit>
                    false
                else
                    this.EnsureInput()

                    let next =
                        if input.MoveNext() then
                            Some input.Current
                        else
                            None

                    match next with
                    | Some ev ->
                        this.ProcessEvent(ev)
                        step ()
                    | None ->
                        ended <- true
                        this.FlushOpen()
                        this.DisposeInput()
                        step ()

            step ()

    interface IEnumerator<Visit> with
        member _.Current = current

    interface IEnumerator with
        member _.Current = box current
        member this.MoveNext() = this.Advance()
        member _.Reset() = raise (NotSupportedException())

    interface IDisposable with
        member this.Dispose() =
            if not disposed then
                disposed <- true
                this.DisposeInput()
                openVisits.Clear()
                ready.Clear()
                current <- Unchecked.defaultof<Visit>

type private VisitsSequence(gap: int, events: seq<Event>) =
    interface IEnumerable<Visit> with
        member _.GetEnumerator() =
            new VisitsEnumerator(gap, events) :> IEnumerator<Visit>

    interface IEnumerable with
        member _.GetEnumerator() =
            new VisitsEnumerator(gap, events) :> IEnumerator

let visits (gap: int) (events: seq<Event>) : seq<Visit> =
    VisitsSequence(gap, events) :> seq<Visit>
