module VelocityIsNoPosition

open Contract
open Solution

#if VIOLATION
let ship: Ship<nmi, h> = { Position = buoy.Position; Velocity = buoy.Position }
#else
let ship: Ship<nmi, h> = { Position = buoy.Position; Velocity = buoy.Velocity }
#endif
