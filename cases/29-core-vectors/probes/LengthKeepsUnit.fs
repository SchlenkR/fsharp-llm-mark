module LengthKeepsUnit

open Contract
open Solution

#if VIOLATION
let way: float<s> = length path
#else
let way: float<m> = length path
#endif
