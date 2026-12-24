open Contract

exception Broken of string

/// Steps that write down what happens to them.
let recorder () =
    let lines = ResizeArray<string>()
    let write line = lines.Add line

    /// A step that works (+), fails (!) or throws (?).
    let act mark name =
        step
            (async {
                write (mark + name)

                return
                    match mark with
                    | "+" -> Ok name
                    | "!" -> Error name
                    | _ -> raise (Broken name)
            })
            (fun it -> async { write ("-" + it) })

    let log () =
        let text = String.concat " " lines
        lines.Clear()
        text
    act, log

let run work = Async.RunSynchronously(Saga.run work, 20000)

let outcome work =
    try
        match run work with
        | Ok value -> $"ok {value}"
        | Error error -> $"error {error}"
    with Broken name -> $"broken {name}"

let act, log = recorder ()
let good, bad, broken = "+", "!", "?"

let straight last =
    saga {
        let! a = act "+" "a"
        let! b = act "+" "b"
        let! c = act last "c"
        return a + b + c
    }

let unstarted = straight good
equal "" (log ())
equal ("ok abc", "+a +b +c") (outcome unstarted, log ())
equal ("ok abc", "+a +b +c") (outcome unstarted, log ())
equal ("error c", "+a +b !c -b -a") (outcome (straight bad), log ())

// The LLM does not see the checks from here on.

equal ("broken c", "+a +b ?c -b -a") (outcome (straight broken), log ())
equal ("broken code", "+a -a") (outcome (saga { let! a = act "+" "a"
                                                if a = "a" then raise (Broken "code")
                                                return a }), log ())

let inner = saga { let! x = act "+" "x"
                   let! y = act "+" "y"
                   return x + y }
equal ("error z", "+a +x +y +b !z -b -y -x -a") (outcome (saga { let! _ = act "+" "a"
                                                                 let! xy = inner
                                                                 let! _ = act "+" "b"
                                                                 return! act "!" "z" }), log ())

let loop count fail =
    saga {
        for number in 1..count do
            let! _ = act "+" (string number)
            if number = fail then
                let! _ = act "!" "stop"
                ()
        return "end"
    }
equal ("ok end", "+1 +2 +3") (outcome (loop 3 0), log ())
equal ("error stop", "+1 +2 !stop -2 -1") (outcome (loop 3 2), log ())

let guarded inside after =
    saga {
        let! _ = act "+" "a"
        let! value =
            saga {
                try
                    let! _ = act "+" "b"
                    let! c = act inside "c"
                    return c
                with Broken name ->
                    let! _ = act "+" "d"
                    return "caught " + name
            }
        let! _ = act after "e"
        return value
    }
equal ("ok caught c", "+a +b ?c -b +d +e") (outcome (guarded broken good), log ())
equal ("error e", "+a +b ?c -b +d !e -d -a") (outcome (guarded broken bad), log ())
equal ("error c", "+a +b !c -b -a") (outcome (guarded bad good), log ())
equal ("error e", "+a +b +c !e -c -b -a") (outcome (guarded good bad), log ())

let counting =
    saga {
        let rounds = ref 0
        while rounds.Value < 100_000 do
            rounds.Value <- rounds.Value + 1
            do! step (async.Return (Ok ())) (fun () -> async.Return ())
        return rounds.Value
    }
equal (Ok 100_000: Result<int, string>) (run counting)
equal (Error 7) (run (saga { for _ in 1..100_000 do
                                 do! step (async.Return (Ok ())) (fun () -> async.Return ())
                             return! step (async.Return (Error 7: Result<unit, int>)) (fun () -> async.Return ()) }))

let shop soldOut declined =
    let lines = ResizeArray<string>()
    let next = ref 0
    let act text = async { do! Async.Sleep 1
                           lines.Add text }
    lines, { Reserve = fun item -> async { do! act $"reserve {item}"
                                           next.Value <- next.Value + 1
                                           return if item = soldOut then Error (SoldOut item) else Ok next.Value }
             Release = fun number -> act $"release {number}"
             Pay = fun amount -> async { do! act $"pay {amount}"
                                         return if declined then Error CardDeclined else Ok "p1" }
             Refund = fun number -> act $"refund {number}" }

let buy soldOut declined amount =
    let lines, shop = shop soldOut declined
    let result = Async.RunSynchronously(order shop ["cup"; "pen"] amount, 5000)
    result, List.ofSeq lines

equal (Ok "gift 3", ["reserve cup"; "reserve pen"; "reserve gift"]) (buy "" false 0m)
equal (Error (SoldOut "gift"), ["reserve cup"; "reserve pen"; "pay 5"; "reserve gift"; "refund p1"; "release 2"; "release 1"]) (buy "gift" false 5m)
equal (Error CardDeclined, ["reserve cup"; "reserve pen"; "pay 5"; "release 2"; "release 1"]) (buy "" true 5m)
equal (Error (SoldOut "pen"), ["reserve cup"; "reserve pen"; "release 1"]) (buy "pen" false 5m)
