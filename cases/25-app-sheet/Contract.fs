module Contract

open Solution

let sheet: string list -> string list = run
let sample = sheet ["SET A1 5"; "SET B1 =A1+A1+1"; "GET B1"; "SET A1 7"; "GET B1"]
