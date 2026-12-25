module ServiceListInService

open Contract
open Solution

#if VIOLATION
let rejected = service "api" { yield! [mail] }
#else
let allowed = deployment "shop" { yield! [mail] }
#endif
