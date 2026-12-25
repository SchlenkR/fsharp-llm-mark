module ServiceInService

open Contract
open Solution

#if VIOLATION
let rejected = service "api" { service "inner" { port 80 } }
#else
let allowed = deployment "shop" { service "inner" { port 80 } }
#endif
