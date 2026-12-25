open Given

let x100, m6 = Camera "X100", Camera "M6"
let ada, bo = Person "Ada", Person "Bo"

let answers events commands =
    let desk = Contract.replay events
    commands |> List.map (fun command -> Desk.decide command desk)

equal
    [Ok [Registered x100]; Error UnknownCamera; Error UnknownCamera; Error UnknownCamera]
    (answers [] [Register x100; Lend (x100, ada); Return (x100, ada); HandOver (x100, ada, bo)])
equal
    [Error AlreadyRegistered; Ok [Lent (x100, ada)]; Error NotLent; Error NotLent; Error UnknownCamera]
    (answers [Registered x100] [Register x100; Lend (x100, ada); Return (x100, ada); HandOver (x100, ada, bo); Lend (m6, ada)])

// The LLM does not see the checks from here on.

equal
    [Error AlreadyRegistered
     Error (LentTo ada)
     Error (LentTo ada)
     Error (LentTo ada)
     Ok [Returned x100]
     Ok [Returned x100; Lent (x100, bo)]
     Ok [Returned x100; Lent (x100, ada)]]
    (answers
        [Registered x100; Lent (x100, ada)]
        [Register x100
         Lend (x100, ada)
         Return (x100, bo)
         HandOver (x100, bo, ada)
         Return (x100, ada)
         HandOver (x100, ada, bo)
         HandOver (x100, ada, ada)])

let anyCommand (random: Random) =
    let camera = Camera (pick random ["a"; "b"; "c"])
    let person () = Person (pick random ["Ada"; "Bo"])

    match random.Next 5 with
    | 0 -> Register camera
    | 1 | 2 -> Lend (camera, person ())
    | 3 -> Return (camera, person ())
    | _ -> HandOver (camera, person (), person ())

// The model is a plain list of events. It looks for the last one about a camera.
let expected (history: Event list) command =
    let last camera =
        history |> List.tryFindBack (function Registered it | Returned it | Lent (it, _) -> it = camera)

    let returned camera person following =
        match last camera with
        | None -> Error UnknownCamera
        | Some (Lent (_, other)) -> if other = person then Ok (Returned camera :: following) else Error (LentTo other)
        | Some _ -> Error NotLent

    match command with
    | Register camera -> if (last camera).IsNone then Ok [Registered camera] else Error AlreadyRegistered
    | Return (camera, person) -> returned camera person []
    | HandOver (camera, person, recipient) -> returned camera person [Lent (camera, recipient)]
    | Lend (camera, person) ->
        match last camera with
        | None -> Error UnknownCamera
        | Some (Lent (_, other)) -> Error (LentTo other)
        | Some _ -> Ok [Lent (camera, person)]

samples 200 (fun random -> List.init 30 (fun _ -> anyCommand random)) (fun commands ->
    let step (desk, history) command =
        let answer = Contract.handle desk command
        equal (expected history command) (Result.map snd answer)
        equal (Result.map snd answer) (Contract.handle (Contract.replay history) command |> Result.map snd)

        match answer with
        | Ok (next, events) -> next, history @ events
        | Error _ -> desk, history

    List.fold step (Desk.empty, []) commands |> ignore)

equal ([], []) (openings typeof<Desk>, leaks typeof<Desk>)

// A new desk leaves the one it came from as it was.
let atAda = Contract.replay [Registered x100; Lent (x100, ada)]
let atBo = List.fold Desk.evolve atAda [Returned x100; Lent (x100, bo)]
equal (Error (LentTo ada), Error (LentTo bo)) (Desk.decide (Lend (x100, bo)) atAda, Desk.decide (Lend (x100, ada)) atBo)
equal (Error UnknownCamera) (Desk.decide (Lend (x100, ada)) Desk.empty)
