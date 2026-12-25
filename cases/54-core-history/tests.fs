open Given

let event user at page = Contract.event user at page
let visit user first last pages = { User = user; First = first; Last = last; Pages = pages }

equal [visit "ada" 0 30 ["/"; "/shop"]; visit "bo" 20 20 ["/"]; visit "bo" 100 100 ["/help"]] Contract.sample
equal [] (visits 60 [] |> List.ofSeq)
equal [visit "a" 0 60 ["1"; "1"]] (visits 60 [event "a" 0 "1"; event "a" 60 "1"] |> List.ofSeq)
equal [visit "a" 0 0 ["1"]; visit "a" 61 61 ["2"]] (visits 60 [event "a" 0 "1"; event "a" 61 "2"] |> List.ofSeq)

// The LLM does not see the checks from here on.

equal
    [visit "c" 0 0 ["1"]; visit "Z" 5 5 ["3"]; visit "a" 5 5 ["2"]; visit "x" 90 90 ["4"]]
    (visits 60 [event "c" 0 "1"; event "a" 5 "2"; event "Z" 5 "3"; event "x" 90 "4"] |> List.ofSeq)

/// Counts how many events have been read and how many enumerators were opened and closed.
let watched (events: seq<Event>) =
    let read, opened, closed = ref 0, ref 0, ref 0

    let source =
        seq {
            opened.Value <- opened.Value + 1

            try
                for event in events do
                    read.Value <- read.Value + 1
                    event
            finally
                closed.Value <- closed.Value + 1
        }

    source, fun () -> read.Value, opened.Value, closed.Value

let endless = Seq.initInfinite (fun index -> event (if index % 2 = 0 then "a" else "b") (index * 40) (string index))
let source, counts = watched endless
let result = visits 60 source
equal (0, 0, 0) (counts ())
equal [visit "a" 0 0 ["0"]; visit "b" 40 40 ["1"]] (result |> Seq.take 2 |> List.ofSeq)
equal (4, 1, 1) (counts ())
equal [visit "a" 0 0 ["0"]] (result |> Seq.take 1 |> List.ofSeq)
equal (7, 2, 2) (counts ())
equal 2 (Contract.firstOf 2 endless).Length

let anyEvents (random: Random) =
    List.init (random.Next 25) (fun _ -> pick random ["a"; "B"; "c"], random.Next 8, pick random ["/"; "/shop"])
    |> List.mapFold (fun at (user, delay, page) -> event user (at + delay) page, at + delay) 0
    |> fst

// The model looks at the whole list: the visits of each user on their own, then the moment each one ends.
let expected gap (events: Event list) =
    let visitsOf (user, events: Event list) =
        (events, []) ||> List.foldBack (fun event visits ->
            match visits with
            | next :: later when next.First - event.At <= gap -> { next with First = event.At; Pages = event.Page :: next.Pages } :: later
            | _ -> visit user event.At event.At [event.Page] :: visits)

    let ending visit =
        events |> List.tryFind (fun event -> event.At - visit.Last > gap) |> Option.map _.At |> Option.defaultValue Int32.MaxValue

    events |> List.groupBy _.User |> List.collect visitsOf |> List.sortWith (fun a b -> compare (ending a, a.First, a.User) (ending b, b.First, b.User))

samples 300 anyEvents (fun events -> equal (expected 6 events) (visits 6 events |> List.ofSeq))

let many = Seq.init 200_000 (fun index -> event $"user{index}" index "/")
equal 200_000 (visits 5 many |> Seq.length)

// Two enumerations of the same result at the same time
do
    let result = visits 60 (Seq.truncate 20 endless)
    use first = result.GetEnumerator()
    use second = result.GetEnumerator()
    let next (it: Collections.Generic.IEnumerator<Visit>) = if it.MoveNext() then Some it.Current else None
    let taken = [for _ in 1..5 do next first, next second]
    equal (taken |> List.map fst) (taken |> List.map snd)
    equal (result |> Seq.truncate 5 |> List.ofSeq |> List.map Some) (taken |> List.map fst)
