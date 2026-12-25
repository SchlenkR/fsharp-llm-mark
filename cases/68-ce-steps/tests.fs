open System.Collections.Generic
open System.IO
open System.Threading
open Contract

type Call =
    | Created of region: string
    | Dropped of DatabaseId
    | Loaded of template: string * DatabaseId
    | HostAdded of string
    | HostRemoved of string
    | Invited of string
    | Revoked of InvitationId

type Ending<'a, 'e> =
    | Finished of Result<'a, 'e>
    | Threw of exn

let expect case expected found =
    if expected <> found then
        failwithf "%s. Expected %A, got %A" case expected found

let expectEnding case expected found =
    match expected, found with
    | Threw original, Threw other when not (obj.ReferenceEquals(original, other)) ->
        failwithf "%s. Expected the original exception object, got another one: %s, %s" case (other.GetType().Name) other.Message
    | Threw original, Finished result -> failwithf "%s. Expected the exception %s, got %A" case original.Message result
    | Finished result, Threw other -> failwithf "%s. Expected %A, got the exception %O" case result other
    | _ -> expect case expected found

let start work =
    try
        Finished (Async.RunSynchronously(work, timeout = 20000))
    with error ->
        Threw error

/// An exception while the saga is built would escape without the name of the case.
let build case create =
    try
        create ()
    with error ->
        failwithf "%s. Building the saga must not execute anything, but it threw %s" case error.Message

/// A provider with two seats that notes every call that has an effect.
let provider note : Hosting =
    let mutable databases = 0
    let mutable invitations = 0
    let mutable hosts = Set ["taken.example"]

    {
        CreateDatabase = fun region ->
            async {
                do! Async.Sleep 1
                databases <- databases + 1
                note (Created region)
                return Ok (DatabaseId databases)
            }
        DropDatabase = fun id -> async { note (Dropped id) }
        LoadTemplate = fun template id ->
            async {
                if template = "unknown" then
                    return Error (UnknownTemplate template)
                else
                    note (Loaded(template, id))
                    return Ok ()
            }
        AddHost = fun host ->
            async {
                if hosts.Contains host then
                    return Error (HostTaken host)
                else
                    hosts <- hosts.Add host
                    note (HostAdded host)
                    return Ok ()
            }
        RemoveHost = fun host ->
            async {
                hosts <- hosts.Remove host
                note (HostRemoved host)
            }
        Invite = fun mail ->
            async {
                if invitations = 2 then
                    return Error (NoSeatLeft mail)
                else
                    invitations <- invitations + 1
                    note (Invited mail)
                    return Ok (InvitationId invitations)
            }
        Revoke = fun id -> async { note (Revoked id) }
    }

let checkSetUp case change workspace ending calls =
    let log = ResizeArray()
    let work = build case (fun () -> setUp (change (provider log.Add)) workspace)
    expect $"{case}, before the start" [] (List.ofSeq log)
    expectEnding case ending (start work)
    expect $"{case}, calls" calls (List.ofSeq log)

let first, second = DatabaseId 1, DatabaseId 2
let timeout = TimeoutException "no answer"

let shop = {
    Template = "shop"
    Host = Some "shop.example"
    Members = ["ann@example.com"; "bob@example.com"]
}

/// Creating the database works in these regions, but loading the template fails.
let failingIn regions error hosting =
    let mutable current = ""

    { hosting with
        CreateDatabase = fun region ->
            async {
                current <- region
                return! hosting.CreateDatabase region
            }
        LoadTemplate = fun template id ->
            async {
                if List.contains current regions then raise error
                return! hosting.LoadTemplate template id
            } }

checkSetUp "Everything works" id shop (Finished (Ok first)) [
    Created "west"
    Loaded("shop", first)
    HostAdded "shop.example"
    Invited "ann@example.com"
    Invited "bob@example.com"
]

checkSetUp "The host is taken" id { shop with Host = Some "taken.example" } (Finished (Error (HostTaken "taken.example"))) [
    Created "west"
    Loaded("shop", first)
    Dropped first
]

checkSetUp "West does not answer" (failingIn ["west"] timeout) { shop with Members = [] } (Finished (Ok second)) [
    Created "west"
    Dropped first
    Created "north"
    Loaded("shop", second)
    HostAdded "shop.example"
]

// The LLM does not see the checks from here on.

let crowd = { shop with Members = shop.Members @ ["eve@example.com"; "joe@example.com"] }

checkSetUp "No seat for the third member" id crowd (Finished (Error (NoSeatLeft "eve@example.com"))) [
    Created "west"
    Loaded("shop", first)
    HostAdded "shop.example"
    Invited "ann@example.com"
    Invited "bob@example.com"
    Revoked(InvitationId 2)
    Revoked(InvitationId 1)
    HostRemoved "shop.example"
    Dropped first
]

checkSetUp "An Error inside try" id { shop with Template = "unknown" } (Finished (Error (UnknownTemplate "unknown"))) [
    Created "west"
    Dropped first
]

checkSetUp
    "An Error of the first step"
    (fun hosting -> { hosting with CreateDatabase = fun _ -> async.Return (Error NoDatabaseLeft) })
    shop
    (Finished (Error NoDatabaseLeft))
    []

checkSetUp
    "West does not answer and the host is taken"
    (failingIn ["west"] timeout)
    { shop with Host = Some "taken.example" }
    (Finished (Error (HostTaken "taken.example")))
    [Created "west"; Dropped first; Created "north"; Loaded("shop", second); Dropped second]

checkSetUp "No region answers" (failingIn ["west"; "north"] timeout) shop (Threw timeout) [
    Created "west"
    Dropped first
    Created "north"
    Dropped second
]

let broken = IOException "broken"

checkSetUp "An exception the handler does not match" (failingIn ["west"] broken) shop (Threw broken) [
    Created "west"
    Dropped first
]

checkSetUp
    "CreateDatabase throws before it returns an Async"
    (fun hosting ->
        { hosting with
            CreateDatabase = fun region -> if region = "west" then raise timeout else hosting.CreateDatabase region })
    { shop with Host = None; Members = [] }
    (Finished (Ok first))
    [Created "north"; Loaded("shop", first)]

checkSetUp
    "An exception in the second round of a loop"
    (fun hosting ->
        { hosting with
            Invite = fun mail ->
                async {
                    if mail = "bob@example.com" then raise broken
                    return! hosting.Invite mail
                } })
    shop
    (Threw broken)
    [Created "west"
     Loaded("shop", first)
     HostAdded "shop.example"
     Invited "ann@example.com"
     Revoked(InvitationId 1)
     HostRemoved "shop.example"
     Dropped first]

let checkTwoStarts () =
    let log = ResizeArray()
    let work = setUp (provider log.Add) { shop with Members = [] }
    expectEnding "The first of two starts" (Finished (Ok first)) (start work)
    log.Clear()
    expectEnding "The second start of the same Async" (Finished (Error (HostTaken "shop.example"))) (start work)
    expect "The second start of the same Async, calls" [Created "west"; Loaded("shop", second); Dropped second] (List.ofSeq log)

checkTwoStarts ()

/// The first start waits in its second step until the second start has finished.
let checkOverlappingStarts () =
    let undone = ResizeArray()
    let numbers = Queue [1; 2]
    use isWaiting = new ManualResetEventSlim()
    use mayFail = new ManualResetEventSlim()

    let work =
        saga {
            let! number =
                step (async { return Ok (numbers.Dequeue()) }) (fun number -> async { undone.Add number })

            do! step
                    (async {
                        if number = 1 then
                            isWaiting.Set()
                            mayFail.Wait 20000 |> ignore
                            return Error "failed"
                        else
                            return Ok ()
                    })
                    (fun () -> async.Return ())

            return number
        }
        |> Saga.run

    let firstStart = Async.StartAsTask work
    isWaiting.Wait 20000 |> ignore
    expectEnding "Two overlapping starts, the second one" (Finished (Ok 2)) (start work)
    mayFail.Set()
    expectEnding "Two overlapping starts, the first one" (Finished (Error "failed")) (start (Async.AwaitTask firstStart))
    expect "Two overlapping starts, undone steps of the first one" [1] (List.ofSeq undone)

checkOverlappingStarts ()

// Small sagas with other types.
type Event =
    | Entered
    | Did of int
    | Refused of int
    | UndoCalled of int
    | UndoFinished of int

type Refusal = Refusal of int

/// The undo starts its work as soon as it is called, as methods that return a Task do.
let act note number =
    step
        (async {
            note (Did number)
            return Ok number
        })
        (fun it ->
            note (UndoCalled it)

            async {
                do! Async.Sleep 1
                note (UndoFinished it)
            })

let refuse note number =
    step
        (async {
            note (Refused number)
            return Error (Refusal number)
        })
        (fun () -> async { note (UndoCalled number) })

let undone numbers = numbers |> List.collect (fun number -> [UndoCalled number; UndoFinished number])

/// Builds the saga once and starts it twice.
let check case create ending events =
    let log = ResizeArray()
    let work = build case (fun () -> Saga.run (create log.Add))
    expect $"{case}, before the start" [] (List.ofSeq log)

    for number in ["first start"; "second start"] do
        log.Clear()
        expectEnding $"{case}, {number}" ending (start work)
        expect $"{case}, events of the {number}" events (List.ofSeq log)

let three isRefused note =
    saga {
        note Entered
        let! one = act note 1
        let! two = act note 2

        if isRefused then
            do! refuse note 3

        return $"{one} {two}"
    }

check "Undo functions after success" (three false) (Finished (Ok "1 2")) [Entered; Did 1; Did 2]

check
    "Undo functions after an Error"
    (three true)
    (Finished (Error (Refusal 3)))
    ([Entered; Did 1; Did 2; Refused 3] @ undone [2; 1])

let nested note =
    saga {
        let! _ = act note 1

        do! saga {
            let! _ = act note 2
            let! _ = act note 3
            return ()
        }

        let! _ = act note 4
        return! refuse note 5
    }

check
    "An Error after a nested saga"
    nested
    (Finished (Error (Refusal 5)))
    ([Did 1; Did 2; Did 3; Did 4; Refused 5] @ undone [4; 3; 2; 1])

/// Named here, because a step and a saga may have different types.
type Case =
    | Works
    | Fails
    | Throws

let guarded inside after note =
    saga {
        let! _ = act note 1

        let! value =
            saga {
                try
                    let! _ = act note 2

                    match inside with
                    | Works -> return! act note 4
                    | Throws -> return raise broken
                    | Fails ->
                        do! refuse note 5
                        return 5
                with _ ->
                    note Entered
                    return! act note 3
            }

        if after = Fails then
            do! refuse note 9

        return value
    }

check
    "A handled exception"
    (guarded Throws Works)
    (Finished (Ok 3): Ending<int, Refusal>)
    ([Did 1; Did 2] @ undone [2] @ [Entered; Did 3])

check
    "An Error after a handled exception"
    (guarded Throws Fails)
    (Finished (Error (Refusal 9)))
    ([Did 1; Did 2] @ undone [2] @ [Entered; Did 3; Refused 9] @ undone [3; 1])

check
    "An Error after a try without an exception"
    (guarded Works Fails)
    (Finished (Error (Refusal 9)))
    ([Did 1; Did 2; Did 4; Refused 9] @ undone [4; 2; 1])

check
    "An Error inside try with a handler for all exceptions"
    (guarded Fails Works)
    (Finished (Error (Refusal 5)))
    ([Did 1; Did 2; Refused 5] @ undone [2; 1])

let direct error note =
    saga {
        try
            note Entered
            return raise error
        with :? TimeoutException ->
            return 12
    }

check "The code inside try throws before any step" (direct timeout) (Finished (Ok 12): Ending<int, Refusal>) [Entered]
check "The code inside try throws an exception without a handler" (direct broken) (Threw broken: Ending<int, Refusal>) [Entered]

check
    "The code of the block throws after a step"
    (fun note ->
        saga {
            let! number = act note 1
            if number = 1 then raise broken
            return number
        })
    (Threw broken: Ending<int, Refusal>)
    (Did 1 :: undone [1])

check
    "The code of the block throws before any step"
    (fun note ->
        saga {
            note Entered
            if true then raise broken
            return! act note 1
        })
    (Threw broken: Ending<int, Refusal>)
    [Entered]

check
    "The handler throws after a step"
    (fun note ->
        saga {
            let! _ = act note 1

            try
                let! _ = act note 2
                raise timeout
            with _ ->
                let! _ = act note 3
                raise broken

            return ()
        })
    (Threw broken: Ending<unit, Refusal>)
    ([Did 1; Did 2] @ undone [2] @ [Did 3] @ undone [3; 1])

type Reading =
    | Read of int
    | Closed

/// Undo and the enumerator may come in any order, so only the reading is noted.
let checkReading case secondRound ending readings =
    let log = ResizeArray()

    let items =
        seq {
            try
                for number in 1..3 do
                    log.Add(Read number)
                    yield number
            finally
                log.Add Closed
        }

    let work =
        saga {
            for number in items do
                let! _ = act ignore number

                if number = 2 then
                    match secondRound with
                    | Works -> ()
                    | Fails -> do! refuse ignore 2
                    | Throws -> raise broken

            return "end"
        }

    expectEnding case ending (start (Saga.run work))
    expect $"{case}, what the loop read" readings (List.ofSeq log)

checkReading "A loop to the end" Works (Finished (Ok "end")) [Read 1; Read 2; Read 3; Closed]
checkReading "A loop with an Error in round 2" Fails (Finished (Error (Refusal 2))) [Read 1; Read 2; Closed]
checkReading "A loop with an exception in round 2" Throws (Threw broken) [Read 1; Read 2; Closed]

let rounds = 100_000

let checkLongLoop case isRefused ending expected =
    let undone = ResizeArray()

    let work =
        saga {
            for number in 1..rounds do
                do! step (async.Return (Ok ())) (fun () -> async { undone.Add number })

            if isRefused then
                do! step (async.Return (Error 7)) (fun () -> async.Return ())

            return 'x'
        }

    expectEnding case ending (start (Saga.run work))
    expect $"{case}, number of undone steps" (List.length expected) undone.Count
    if List.ofSeq undone <> expected then failwithf "%s. Expected the last step to be undone first, got another order" case

checkLongLoop "A loop with 100000 rounds" false (Finished (Ok 'x')) []
checkLongLoop "An Error after 100000 rounds" true (Finished (Error 7)) [rounds .. -1 .. 1]
