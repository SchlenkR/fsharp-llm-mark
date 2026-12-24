module Solution

open System
open System.Collections
open System.Collections.Generic
open Given

type private OpenVisit =
    { User: string
      First: int
      Last: int
      PagesRev: string list }

let private compareOpen (a: OpenVisit) (b: OpenVisit) =
    let byFirst = compare a.First b.First
    if byFirst <> 0 then byFirst else String.CompareOrdinal(a.User, b.User)

let private toVisit (v: OpenVisit) : Visit =
    { User = v.User
      First = v.First
      Last = v.Last
      Pages = List.rev v.PagesRev }

type private Phase =
    | Reading
    | Finishing
    | Finished

type private VisitEnumerator(gap: int, events: seq<Event>) =
    let active = ResizeArray<OpenVisit>()
    let mutable input: IEnumerator<Event> = Unchecked.defaultof<IEnumerator<Event>>
    let mutable inputStarted = false
    let mutable inputDisposed = false
    let mutable disposed = false
    let mutable phase = Reading
    let mutable pending: OpenVisit[] = Array.empty
    let mutable pendingIndex = 0
    let mutable currentEvent: Event = Unchecked.defaultof<Event>
    let mutable finalBatch: Visit[] = Array.empty
    let mutable finalIndex = 0
    let mutable current: Visit = Unchecked.defaultof<Visit>

    let ensureInput () =
        if not inputStarted then
            let e = events.GetEnumerator()
            input <- e
            inputStarted <- true

    let disposeInput () =
        if inputStarted && not inputDisposed then
            inputDisposed <- true
            let e = input
            input <- Unchecked.defaultof<IEnumerator<Event>>
            e.Dispose()

    let takeExpired (now: int) : OpenVisit[] =
        let mutable expired: ResizeArray<OpenVisit> = Unchecked.defaultof<ResizeArray<OpenVisit>>
        let mutable i = active.Count - 1
        while i >= 0 do
            let v = active.[i]
            if int64 now - int64 v.Last > int64 gap then
                if Object.ReferenceEquals(expired, null) then
                    expired <- ResizeArray<OpenVisit>()
                expired.Add v
                active.RemoveAt i
            i <- i - 1
        if Object.ReferenceEquals(expired, null) then
            Array.empty
        else
            let arr = expired.ToArray()
            Array.sortInPlaceWith compareOpen arr
            arr

    let findUser (user: string) : int =
        let mutable i = 0
        let mutable found = -1
        while i < active.Count && found < 0 do
            if String.Equals(active.[i].User, user, StringComparison.Ordinal) then
                found <- i
            i <- i + 1
        found

    let updateActive (e: Event) =
        let idx = findUser e.User
        if idx >= 0 then
            let v = active.[idx]
            active.[idx] <- { v with Last = e.At; PagesRev = e.Page :: v.PagesRev }
        else
            active.Add
                { User = e.User
                  First = e.At
                  Last = e.At
                  PagesRev = [ e.Page ] }

    let clearState () =
        current <- Unchecked.defaultof<Visit>
        pending <- Array.empty
        pendingIndex <- 0
        currentEvent <- Unchecked.defaultof<Event>
        finalBatch <- Array.empty
        finalIndex <- 0
        active.Clear()

    let startFinishing () =
        disposeInput()
        let sorted = active.ToArray()
        Array.sortInPlaceWith compareOpen sorted
        finalBatch <- sorted |> Array.map toVisit
        active.Clear()
        phase <- Finishing
        finalIndex <- 0

    interface IEnumerator<Visit> with
        member _.Current = current

        member _.Dispose() =
            if not disposed then
                disposed <- true
                clearState()
                disposeInput()

    interface IEnumerator with
        member this.Current = box current

        member this.MoveNext() =
            try
                current <- Unchecked.defaultof<Visit>
                if disposed || phase = Finished then
                    false
                else
                    if phase = Finishing then
                        if finalIndex < finalBatch.Length then
                            current <- finalBatch.[finalIndex]
                            finalIndex <- finalIndex + 1
                            if finalIndex = finalBatch.Length then
                                finalBatch <- Array.empty
                                phase <- Finished
                            true
                        else
                            finalBatch <- Array.empty
                            phase <- Finished
                            false
                    else
                        let mutable result = false
                        let mutable keepReading = true
                        while keepReading && not result do
                            if pendingIndex < pending.Length then
                                current <- toVisit pending.[pendingIndex]
                                pendingIndex <- pendingIndex + 1
                                if pendingIndex = pending.Length then
                                    let e = currentEvent
                                    currentEvent <- Unchecked.defaultof<Event>
                                    pending <- Array.empty
                                    pendingIndex <- 0
                                    updateActive e
                                result <- true
                            else
                                ensureInput()
                                if input.MoveNext() then
                                    let e = input.Current
                                    let expired = takeExpired e.At
                                    if expired.Length > 0 then
                                        pending <- expired
                                        pendingIndex <- 0
                                        currentEvent <- e
                                    else
                                        updateActive e
                                else
                                    startFinishing()
                                    keepReading <- false
                                    if finalIndex < finalBatch.Length then
                                        current <- finalBatch.[finalIndex]
                                        finalIndex <- finalIndex + 1
                                        if finalIndex = finalBatch.Length then
                                            finalBatch <- Array.empty
                                            phase <- Finished
                                        result <- true
                                    else
                                        phase <- Finished
                                        result <- false
                        result
            with _ ->
                disposed <- true
                phase <- Finished
                clearState()
                disposeInput()
                reraise()

        member _.Reset() = raise (NotSupportedException())

type private VisitSequence(gap: int, events: seq<Event>) =
    interface IEnumerable<Visit> with
        member _.GetEnumerator() = new VisitEnumerator(gap, events) :> IEnumerator<Visit>

    interface IEnumerable with
        member this.GetEnumerator() = (this :> IEnumerable<Visit>).GetEnumerator() :> IEnumerator

let visits (gap: int) (events: seq<Event>) : seq<Visit> =
    VisitSequence(gap, events) :> seq<Visit>
