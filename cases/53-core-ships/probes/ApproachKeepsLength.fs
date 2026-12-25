module ApproachKeepsLength

open Contract
open Solution

[<Measure>] type km

#if VIOLATION
let result: Approach<km, h> = closestApproach ferry buoy
#else
let result: Approach<nmi, h> = closestApproach ferry buoy
#endif
