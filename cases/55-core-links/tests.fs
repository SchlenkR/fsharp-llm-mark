open System.Threading
open Contract

let run work = Async.RunSynchronously(work, timeout = 10000)

type Log() =
    let gate = obj ()
    let mutable started: int list = []
    let mutable running = 0
    let mutable most = 0
    let mutable cancelled = 0

    member _.Started = List.rev started
    member _.Most = most
    member _.Cancelled = cancelled
    member _.Running = running

    member private _.Enter number =
        lock gate (fun () ->
            started <- number :: started
            running <- running + 1
            most <- max most running)

        { new IDisposable with member _.Dispose() = lock gate (fun () -> running <- running - 1) }

    member this.Watch number (work: Async<'a>) =
        async {
            use! _ = Async.OnCancel(fun () -> lock gate (fun () -> cancelled <- cancelled + 1))
            use _ = this.Enter number
            return! work
        }

let slow milliseconds value =
    async {
        do! Async.Sleep(milliseconds: int)
        return value
    }

let log = Log()
let work: Async<Result<int list, LinkProblem>> = traverseParallel 3 (fun it -> log.Watch it (slow (40 - it) (Ok (it * 10)))) [1..12]
equal [] log.Started
equal (Ok [for it in 1..12 -> it * 10]) (run work)
equal 3 log.Most
equal [1..12] (List.sort log.Started)
equal (Ok [for it in 1..12 -> it * 10]) (run work)
equal 24 log.Started.Length

// The LLM does not see the checks from here on.

let single = Log()
equal (Ok [1..20]: Result<int list, LinkProblem>) (run (traverseParallel 1 (fun it -> single.Watch it (slow 1 (Ok it))) [1..20]))
equal ([1..20], 1) (single.Started, single.Most)

equal (Ok []) (run (checkLinks (fun _ -> async { return Error TimedOut }) []))

let failing = Log()

let check number =
    failing.Watch number (
        match number with
        | 1 -> slow 5000 (Ok 1)
        | 2 -> slow 60 (Error (NotFound "two"))
        | 3 -> slow 5000 (Error TimedOut)
        | _ -> slow 10 (Ok number)
    )

let watch = Diagnostics.Stopwatch.StartNew()
equal (Error (NotFound "two")) (run (traverseParallel 3 check [1..40]))
equal true (watch.ElapsedMilliseconds < 3000L)
equal ([1; 2; 3], 2) (List.sort failing.Started, failing.Cancelled)

let outside = Log()
let source = new CancellationTokenSource()
let task = Async.StartAsTask(traverseParallel 2 (fun it -> outside.Watch it (slow 5000 (Ok it: Result<int, unit>))) [1..9], cancellationToken = source.Token)
SpinWait.SpinUntil((fun () -> outside.Started.Length = 2), 3000) |> ignore
source.Cancel()
if not (SpinWait.SpinUntil((fun () -> task.IsCompleted && outside.Running = 0), 3000)) then failwithf "Expected the end, got %A, %i running, %i cancelled, %A" task.Status outside.Running outside.Cancelled outside.Started
equal (false, 2, 2) (task.IsCompletedSuccessfully, outside.Started.Length, outside.Cancelled)

let failure =
    try
        run (traverseParallel 2 (fun it -> async { return if it = 2 then invalidOp "broken" else (Ok it: Result<int, unit>) }) [1..3]) |> ignore
        "none"
    with error -> error.GetBaseException().Message

equal "broken" failure
equal [] (uses "RunSynchronously" @ uses "Task`1.get_Result")
equal false (references.Value.Contains "Task.Wait")

// Building the Async calls no check, not even its first lines.
let calls = ref 0

let counted: Async<Result<int list, string>> =
    traverseParallel 2 (fun it -> Interlocked.Increment calls |> ignore; async { return Ok it }) [1..4]

equal 0 calls.Value
equal (Ok [1..4], 4) (run counted, calls.Value)
