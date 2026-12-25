module PreviousStartFitsValue

open Solution

#if VIOLATION
let rejected: int list = run (previous 0 "low") [1; 2]
#else
let allowed: int list = run (previous 0 5) [1; 2]
#endif
