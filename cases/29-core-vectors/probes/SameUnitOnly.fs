module SameUnitOnly

open Contract
open Solution

let way: Vector<m> = { x = 1.0<m>; y = 2.0<m> }
let time: Vector<s> = { x = 1.0<s>; y = 2.0<s> }

#if VIOLATION
let mixed = way + time
#else
let mixed = way + way
#endif
