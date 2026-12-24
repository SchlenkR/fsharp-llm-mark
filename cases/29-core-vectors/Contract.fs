module Contract

open Solution

[<Measure>] type m
[<Measure>] type s

let velocity: Vector<m/s> = { x = 3.0<m/s>; y = 4.0<m/s> }
let path: Vector<m> = velocity * 2.0<s>
let target: Vector<m> = path + { x = 1.0<m>; y = -1.0<m> }
let distance: float<m> = length path
let sum: Vector<m> = total [path; target]
let nothing: Vector<s> = total []
