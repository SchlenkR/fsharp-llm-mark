module ProductHasNewUnit

open Contract
open Solution

#if VIOLATION
let way: Vector<kn> = ferry.Velocity * 2.0<h>
#else
let way: Vector<nmi> = ferry.Velocity * 2.0<h>
#endif
