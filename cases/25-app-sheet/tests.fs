equal ["OK"; "OK"; "11"; "OK"; "15"] Contract.sample
equal [] (run [])
equal ["0"; "OK"; "-12"; "OK"; "3"; "0"] (run ["GET Z9"; "SET A1 -12"; "GET A1"; "SET A2 =3"; "GET A2"; "GET A3"])
equal ["OK"; "OK"; "OK"; "OK"; "8"; "OK"; "14"]
    (run ["SET D1 =B1+C1"; "SET B1 =A1+1"; "SET C1 =A1+1"; "SET A1 3"; "GET D1"; "SET A1 6"; "GET D1"])

// The LLM does not see the checks from here on.

equal ["CYCLE"; "0"; "OK"; "OK"; "CYCLE"; "OK"; "4"; "OK"; "OK"; "9"]
    (run ["SET A1 =A1"; "GET A1"; "SET A1 =B1"; "SET B1 =C1+1"; "SET C1 =2+A1"; "SET C1 3"; "GET A1"; "SET B1 9"; "SET C1 =A1"; "GET C1"])

let invalid = [
    ""; "GET"; "GET a1"; "GET A0"; "GET A10"; "GET A1 "; " GET A1"; "GET  A1"; "get A1"; "SET A1"; "SET A1 "; "SET A1 x"
    "SET A1 1 2"; "SET A1 ="; "SET A1 =B1+"; "SET A1 =+B1"; "SET A1 =B1-1"; "SET A1 =-1"; "SET A1 = B1"; "SET A1 -"; "SET A1 +1"; "SET B B1"
]

equal (invalid |> List.map (fun _ -> "INVALID")) (run invalid)
equal ["OK"; "INVALID"; "5"] (run ["SET A1 5"; "SET A1 =A1x"; "GET A1"])
