module Contract

open Solution

let warehouse: string list -> string list = run
let sample = warehouse ["RECEIVE bolt 10"; "RESERVE o1 bolt 3"; "STOCK bolt"; "UNDO"; "STOCK bolt"]
