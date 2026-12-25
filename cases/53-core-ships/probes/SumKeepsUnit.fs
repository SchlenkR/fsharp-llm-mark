module SumKeepsUnit

open Contract
open Solution

#if VIOLATION
let sum: Vector<kn> = ferry.Position + buoy.Position
#else
let sum: Vector<nmi> = ferry.Position + buoy.Position
#endif
