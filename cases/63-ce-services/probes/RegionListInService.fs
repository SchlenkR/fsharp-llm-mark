module RegionListInService

open Contract
open Solution

#if VIOLATION
let rejected = service "api" { yield! [region "us"] }
#else
let allowed = service "api" { yield! [port 80] }
#endif
