module ScanStartFitsFolder

open Solution

let count (total: int) (text: string) = total + text.Length

#if VIOLATION
let rejected: int list = run (scan count "none" "low") [1; 2]
#else
let allowed: int list = run (scan count 0 "low") [1; 2]
#endif
