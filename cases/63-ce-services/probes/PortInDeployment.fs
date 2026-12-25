module PortInDeployment

open Contract
open Solution

#if VIOLATION
let rejected = deployment "shop" { port 80 }
#else
let allowed = deployment "shop" { region "us" }
#endif
