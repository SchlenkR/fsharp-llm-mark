module ApproachKeepsTime

open Contract
open Solution

[<Measure>] type s

#if VIOLATION
let result: Approach<nmi, s> = closestApproach ferry buoy
#else
let result: Approach<nmi, h> = closestApproach ferry buoy
#endif
