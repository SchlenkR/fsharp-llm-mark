module ProductHasNewUnit

open Contract
open Solution

#if VIOLATION
let way: Vector<m> = velocity * 2.0
#else
let way: Vector<m/s> = velocity * 2.0
#endif
