open Contract
open Given

let issue path problem = { Path = path; Problem = problem }
let form = { Name = " Ada "; Express = false; Address = { Street = "Main 1"; Zip = "123" }; Items = [{ Code = "cup"; Count = 2 }; { Code = "pen"; Count = 1 }] }
let known = ["cup"; "pen"]

equal (Ok ("Ada", "Main 1, 123", ["cup", 2; "pen", 1])) (order known form)
equal (Ok ("Ada", "Main 1, 123", [])) (order known { form with Items = [] })
equal (Error [issue ["items"] (TooSmall 1)]) (order known { form with Items = []; Express = true })

// The LLM does not see the checks from here on.

equal
    (Error [
        issue ["name"] Missing
        issue ["address"; "street"] Missing
        issue ["address"; "zip"] Missing
        issue ["items"; "0"; "code"] Missing
        issue ["items"; "0"; "count"] (TooSmall 1)
        issue ["items"; "2"; "code"] (Unknown "bag")
    ])
    (order known {
        Name = ""
        Express = true
        Address = { Street = ""; Zip = "" }
        Items = [{ Code = ""; Count = 0 }; { Code = "pen"; Count = 1 }; { Code = "bag"; Count = 5 }]
    })

// Joined checks are all evaluated, dependent ones are not.
let calls = ResizeArray<string>()

let probe name result =
    calls.Add name
    result

let fail text : Result<int, Issue<string> list> = Error [issue [] text]

let joined =
    validate {
        let! a = probe "a" (fail "first")
        and! b = probe "b" (Ok "x")
        and! _ = probe "c" (fail "second")
        and! c, d = probe "d" (Ok (1.5, true))
        let! e = probe "e" (fail "later")
        return a, b, c, d, e
    }
equal (Error [issue [] "first"; issue [] "second"]) joined
equal ["a"; "b"; "c"; "d"] (List.ofSeq calls)
calls.Clear()

let checkOne value : Result<int, Issue<string> list> = Ok value

let dependent =
    validate {
        let! a = checkOne 1
        calls.Add "b"
        do! ensure "stop" (a > 1)
        calls.Add "c"
        do! ensure "later" false
        return a
    }
equal (Error [issue [] "stop"]) dependent
equal ["b"] (List.ofSeq calls)

let choice large =
    validate {
        if large then
            do! ensure 'x' false

        return! Ok 5
    }
equal (Ok 5, Error [issue [] 'x']) (choice false, choice true)

let positive n = if n > 0 then Ok (n * 2) else Error [issue ["n"] n]
equal (Ok [2; 4]) (each positive [1; 2])
equal (Error [issue ["1"; "n"] -1; issue ["2"; "n"] -2]) (each positive [1; -1; -2])
equal (Ok 50_000) (each positive [1..50_000] |> Result.map List.length)
