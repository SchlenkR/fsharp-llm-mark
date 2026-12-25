module DistanceIsNoTime

open Contract
open Solution

#if VIOLATION
let wait: float<h> = approach.Distance
#else
let wait: float<h> = approach.After
#endif
