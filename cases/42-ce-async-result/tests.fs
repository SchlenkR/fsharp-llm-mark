open Contract

let events = ResizeArray<string>()

let note text = events.Add text

let taken () =
    let found = List.ofSeq events
    events.Clear()
    found

let openFile name =
    async {
        note "open"

        if name = "" then
            return Error (CannotOpen name)
        else
            return Ok { new IDisposable with member _.Dispose() = note "close" }
    }

let copyText text =
    let read _ =
        async {
            note "read"
            return if text = "broken" then invalidOp "disk" else text
        }

    let check (it: string) =
        note "check"
        if it.Length > 6 then Error (TooLong it.Length) else Ok ()

    copy openFile read check

let run work = Async.RunSynchronously(work, timeout = 5000)

let work = copyText "four" "a.txt"
equal [] (taken ())
equal (Ok 4) (run work)
equal ["open"; "read"; "check"; "close"] (taken ())
equal (Ok 4) (run work)
equal ["open"; "read"; "check"; "close"] (taken ())

// The LLM does not see the checks from here on.

equal (Error (TooLong 7)) (run (copyText "1234567" "a.txt"))
equal ["open"; "read"; "check"; "close"] (taken ())
equal (Error Empty) (run (copyText "" "a.txt"))
equal ["open"; "read"; "check"; "close"] (taken ())
equal (Error (CannotOpen "")) (run (copyText "four" ""))
equal ["open"] (taken ())

let failure =
    try
        run (copyText "broken" "a.txt") |> ignore
        "none"
    with error -> error.Message

equal "disk" failure
equal ["open"; "read"; "close"] (taken ())

let wait: Async<unit> =
    async {
        do! Async.Sleep 1
        note "waited"
    }

let mixed number: Async<Result<string, string list>> =
    asyncResult {
        do! wait
        let! half = if number % 2 = 0 then Ok (number / 2) else Error ["odd"]
        note "half"
        let! text = async { return Ok (string half) }

        if half > 10 then
            note "large"

        return! async { return Ok (text + "!") }
    }

equal [] (taken ())
equal (Ok "4!") (run (mixed 8))
equal ["waited"; "half"] (taken ())
equal (Ok "20!") (run (mixed 40))
equal ["waited"; "half"; "large"] (taken ())
equal (Error ["odd"]) (run (mixed 7))
equal ["waited"] (taken ())

let guarded stop: Async<Result<int, string>> =
    asyncResult {
        note "start"

        if stop then
            return! Error "stopped"

        note "after"
        return 1
    }

let first, second = guarded false, guarded true
equal [] (taken ())
equal (Ok 1) (run first)
equal ["start"; "after"] (taken ())
equal (Error "stopped") (run second)
equal ["start"] (taken ())

equal [] (uses "RunSynchronously" @ uses "Task.Wait" @ uses "Task`1.get_Result")
