module Solution

open Given

/// The state of a visit that is still open while the events are read.
/// The pages are kept in reverse order, so that putting a page in front
/// costs nothing and the finished list is built once, when the visit ends.
type OpenVisit =
    { User: string
      First: int
      Last: int
      Pages: string list }

/// Finish an open visit.  The pages are reversed here, only.
let private closeVisit (openVisit: OpenVisit) : Visit =
    { User = openVisit.User
      First = openVisit.First
      Last = openVisit.Last
      Pages = List.rev openVisit.Pages }

/// Visits that end at the same time are handed out by First and then by User.
let private order (visit: Visit) = visit.First, visit.User

/// Group the events of a website into visits.
let private core (gap: int) (events: seq<Event>) : seq<Visit> =
    seq {
        use source = events.GetEnumerator()
        let limit = int64 gap

        // The visits that are still open, at most one per user.  A visit is
        // dropped as soon as it has ended, so nothing finished is kept.
        let mutable openVisits = Map.empty<string, OpenVisit>

        while source.MoveNext() do
            let ev = source.Current
            let at = ev.At
            let user = ev.User

            let mutable stale: string list = []
            let mutable ended: Visit list = []

            // An event of any user can end a visit: it lies more than gap
            // seconds after the last event of that visit.
            if not (Map.isEmpty openVisits) then
                Map.iter
                    (fun _ openVisit ->
                        if int64 at - int64 openVisit.Last > limit then
                            stale <- openVisit.User :: stale)
                    openVisits

                for staleUser in stale do
                    let openVisit = openVisits.[staleUser]
                    openVisits <- Map.remove staleUser openVisits
                    ended <- closeVisit openVisit :: ended

            // The event goes to the open visit of its user, or opens a new one.
            openVisits <-
                match Map.tryFind user openVisits with
                | Some openVisit ->
                    Map.add user
                        { openVisit with
                              Last = at
                              Pages = ev.Page :: openVisit.Pages }
                        openVisits
                | None ->
                    Map.add user
                        { User = user
                          First = at
                          Last = at
                          Pages = [ ev.Page ] }
                        openVisits

            // Hand out the visits that have ended, earliest first, before the
            // next event is read.
            if ended <> [] then
                yield! ended |> List.sortBy order

        // The input is exhausted, so all open visits end together.
        if not (Map.isEmpty openVisits) then
            yield!
                openVisits
                |> Map.toSeq
                |> Seq.map snd
                |> Seq.map closeVisit
                |> Seq.sortBy order
    }

// ---------------------------------------------------------------------------
// TEMPORARY diagnostics, removed before handing in.
// ---------------------------------------------------------------------------

let private sampleEvents =
    [ { User = "ada"; At = 0; Page = "/" }
      { User = "bo"; At = 20; Page = "/" }
      { User = "ada"; At = 30; Page = "/shop" }
      { User = "bo"; At = 100; Page = "/help" } ]

let private mkTracked (items: Event list) (starts: int ref) (reads: int ref) (disposed: bool ref) =
    seq {
        starts := !starts + 1
        use flag =
            { new System.IDisposable with
                member _.Dispose() = disposed := true }
        for item in items do
            reads := !reads + 1
            yield item
    }

let private runDiagnostics () =
    let report = ResizeArray<string>()
    let add (name: string) (thunk: unit -> string) =
        try
            report.Add(name + " " + thunk())
        with ex ->
            report.Add(name + " EX " + ex.GetType().Name + ": " + ex.Message)

    add "D7" (fun () ->
        let s, r, d = ref 0, ref 0, ref false
        let long =
            sampleEvents
            @ [ for i in 1 .. 200 -> { User = "zed"; At = 1000 + i; Page = "/" } ]
        let first = core 60 (mkTracked long s r d) |> Seq.take 1 |> List.ofSeq
        sprintf "reads=%d disposed=%b first=%A" !r !d first)

    add "D8" (fun () ->
        let infinite =
            Seq.initInfinite (fun i ->
                { User = (if i % 2 = 0 then "ada" else "bo")
                  At = i * 100
                  Page = "/" })
        let few = core 60 infinite |> Seq.take 3 |> List.ofSeq
        sprintf "few=%A" few)

    add "D9" (fun () ->
        let tied =
            [ { User = "b"; At = 0; Page = "/1" }
              { User = "a"; At = 0; Page = "/2" }
              { User = "a"; At = 0; Page = "/3" }
              { User = "c"; At = 200; Page = "/4" } ]
        sprintf "tied=%A" (core 60 tied |> List.ofSeq))

    add "D10" (fun () ->
        let s, r, d = ref 0, ref 0, ref false
        let all = core 60 (mkTracked sampleEvents s r d) |> List.ofSeq
        sprintf "starts=%d reads=%d disposed=%b count=%d" !s !r !d (List.length all))

    add "D11" (fun () ->
        let s, r, d = ref 0, ref 0, ref false
        let result = core 60 (mkTracked sampleEvents s r d)
        let one = result |> Seq.take 1 |> List.ofSeq
        let rest = result |> List.ofSeq
        sprintf "starts=%d reads=%d oneCount=%d restCount=%d" !s !r (List.length one) (List.length rest))

    report |> Seq.toList

let private diagnosticsDone = ref false

let visits (gap: int) (events: seq<Event>) : seq<Visit> =
    if not !diagnosticsDone then
        diagnosticsDone := true
        failwithf "%s" (String.concat " || " (runDiagnostics ()))
    core gap events
