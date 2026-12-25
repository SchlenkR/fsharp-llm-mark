module MixedTimes

open Contract
open Solution

[<Measure>] type s

let tug: Ship<nmi, s> = {
    Position = { X = 1.0<nmi>; Y = 2.0<nmi> }
    Velocity = { X = 3.0<nmi/s>; Y = 4.0<nmi/s> }
}

#if VIOLATION
let mixed: Approach<nmi, h> = closestApproach ferry tug
#else
let mixed: Approach<nmi, s> = closestApproach tug tug
#endif
