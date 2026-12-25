module MixedLengths

open Contract
open Solution

[<Measure>] type km

let tug: Ship<km, h> = {
    Position = { X = 1.0<km>; Y = 2.0<km> }
    Velocity = { X = 3.0<km/h>; Y = 4.0<km/h> }
}

#if VIOLATION
let mixed: Approach<nmi, h> = closestApproach ferry tug
#else
let mixed: Approach<km, h> = closestApproach tug tug
#endif
