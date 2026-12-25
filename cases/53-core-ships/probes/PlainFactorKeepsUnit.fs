module PlainFactorKeepsUnit

open Contract
open Solution

#if VIOLATION
let way: Vector<nmi> = ferry.Velocity * 2.0
#else
let way: Vector<kn> = ferry.Velocity * 2.0
#endif
