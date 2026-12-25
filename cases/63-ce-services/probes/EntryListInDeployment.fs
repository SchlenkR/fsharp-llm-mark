module EntryListInDeployment

open Contract
open Solution

#if VIOLATION
let rejected = deployment "shop" { yield! common }
#else
let allowed = service "api" { yield! common }
#endif
