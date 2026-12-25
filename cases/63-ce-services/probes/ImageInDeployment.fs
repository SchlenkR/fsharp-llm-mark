module ImageInDeployment

open Contract
open Solution

#if VIOLATION
let rejected = deployment "shop" { image "api:2" }
#else
let allowed = service "api" { image "api:2" }
#endif
