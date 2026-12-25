open System.Threading
open System.Threading.Tasks
open Contract

let expect case expected found =
    if expected <> found then
        failwithf "%s. Expected %A, got %A" case expected found

let check case expected flow inputs =
    let outputs =
        try
            run flow inputs
        with error ->
            failwithf "%s, inputs %A. Expected %A, got the exception %s" case inputs expected error.Message

    expect $"%s{case}, inputs %A{inputs}" expected outputs

let hour used peak highHours = { Used = used; Peak = peak; HighHours = highHours }

check "usage" [0; 300; 100] usage [1200; 1500; 1600]

check
    "report"
    [hour 0 0 0; hour 300 300 1; hour 100 300 0; hour 500 500 1; hour 400 500 2]
    report
    [1200; 1500; 1600; 2100; 2500]

check "report without readings" [] report []

// The LLM does not see the checks from here on.

expect "a second run of report starts with empty memories" [hour 0 0 0; hour 900 900 1] (summarize [100; 1000])

let usageTwice =
    flow {
        let! first = usage
        let! second = usage
        return first, second
    }

check "the same flow on two lines" [0, 0; 3, 3; 4, 4] usageTwice [10; 13; 17]

let limits =
    flow {
        let! low = hoursAbove 100
        let! high = hoursAbove 400
        return low, high
    }

check
    "the same function with two limits on two lines"
    [0, 0; 1, 0; 2, 1; 0, 0; 1, 1]
    limits
    [0; 200; 700; 750; 1250]

type Door =
    | Open
    | Closed
    | Locked of code: string

let doorHistory =
    flow {
        let! door = input
        let! last = previous Closed door
        let! beforeLast = previous None (Some last)
        let! openings = scan (fun count it -> if it = Open then count + 1 else count) 0 door
        let! codes = scan (fun codes it -> match it with Locked code -> code :: codes | Open | Closed -> codes) [] door
        return beforeLast, last, openings, codes
    }

check
    "a block with memories of four types"
    [None, Closed, 1, []
     Some Closed, Open, 1, ["17"]
     Some Open, Locked "17", 2, ["17"]
     Some(Locked "17"), Open, 2, ["42"; "17"]]
    doorHistory
    [Open; Locked "17"; Open; Locked "42"]

let prepaid =
    flow {
        let! used = input
        let! credit =
            scan
                (fun credit used ->
                    match credit with
                    | Some credit when credit >= used -> Some(credit - used)
                    | _ -> None)
                (Some 10)
                used
        let! before = previous (Some 10) credit
        return before, credit
    }

check
    "None as a remembered value is not an empty memory"
    [Some 10, Some 6; Some 6, None; None, None]
    prepaid
    [4; 9; 1]

check "a block with return only" [7; 7] (flow { return 7 }) [Open; Closed]
check "input without a block" [Open; Closed] input [Open; Closed]
check "previous without a block" [0; 5; 5] (previous 0 5) [(); (); ()]
check "scan without a block" [15; 20] (scan (+) 10 5) [(); ()]
expect "previous with functions as values" [5; 6] (run (previous id ((+) 1)) [(); ()] |> List.map (fun it -> it 5))

type Line =
    | Upper
    | Argument
    | Lower

type Call = {
    Line: Line
    State: int
    Value: int
}

let calls = ResizeArray<Call>()

let recorded line state value =
    calls.Add { Line = line; State = state; Value = value }
    state + value

let recording =
    flow {
        let! value = input
        let! sum = scan (recorded Upper) 0 value
        let! sumOfSums = scan (recorded Lower) 100 (recorded Argument 0 sum)
        return sumOfSums
    }

check "a scan without inputs" [] (scan (recorded Upper) 0 1) List.empty<Door>
expect "a scan without inputs, calls of the folder" [] (List.ofSeq calls)
check "two scans" [102; 109] recording [2; 5]

expect
    "two scans, every let! line runs once per step from top to bottom"
    [{ Line = Upper; State = 0; Value = 2 }
     { Line = Argument; State = 0; Value = 2 }
     { Line = Lower; State = 100; Value = 2 }
     { Line = Upper; State = 2; Value = 5 }
     { Line = Argument; State = 0; Value = 7 }
     { Line = Lower; State = 102; Value = 7 }]
    (List.ofSeq calls)

let forecast =
    flow {
        let! reading = input
        let! before = previous 0 reading
        let next = run (hoursAbove 6) [before; reading; reading + 50]
        let! total = scan (+) 0 reading
        return next, total
    }

check
    "a run inside a step of another run"
    [[0; 1; 2], 10; [0; 0; 1], 25; [0; 1; 2], 47]
    forecast
    [10; 15; 22]

/// Both runs meet between their let! lines, so that they really overlap.
let usageWith (meeting: Barrier) =
    let meet () =
        if not (meeting.SignalAndWait 10000) then
            failwith "Two overlapping runs. Expected both to continue, but one run waits for the other or has failed"

    flow {
        let! reading = input
        meet ()
        let! before = previous reading reading
        meet ()
        let! total = scan (+) 0 reading
        meet ()
        return reading - before, total
    }

let overlapping =
    use meeting = new Barrier 2
    let shared = usageWith meeting
    let start inputs = Task.Factory.StartNew((fun () -> run shared inputs), TaskCreationOptions.LongRunning)
    let runs = [start [100; 150; 250; 260]; start [7000; 7001; 7003; 7006]]
    runs |> List.map _.GetAwaiter().GetResult()

expect
    "two overlapping runs of the same flow"
    [[0, 100; 50, 250; 100, 500; 10, 760]
     [0, 7000; 1, 14001; 2, 21004; 3, 28010]]
    overlapping

let anyReadings random =
    several random 30 (fun it -> it.Next 600) |> List.scan (+) 1000

samples 100 anyReadings (fun readings ->
    let used = 0 :: (List.pairwise readings |> List.map (fun (before, reading) -> reading - before))
    let peaks = List.scan max 0 used |> List.tail
    let highHours = List.scan (fun hours used -> if used > 250 then hours + 1 else 0) 0 used |> List.tail
    check "report over random readings" (List.map3 hour used peaks highHours) report readings)
