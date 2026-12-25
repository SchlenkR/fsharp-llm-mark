module PositionPlusVelocity

open Contract
open Solution

#if VIOLATION
let next: Vector<nmi> = ferry.Position + ferry.Velocity
#else
let next: Vector<nmi> = ferry.Position + ferry.Velocity * 1.0<h>
#endif
