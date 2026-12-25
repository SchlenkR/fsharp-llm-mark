module RegionInService

open Contract
open Solution

#if VIOLATION
let rejected = service "api" { region "us" }
#else
let allowed = service "api" { port 80 }
#endif
