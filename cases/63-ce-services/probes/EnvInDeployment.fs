module EnvInDeployment

open Contract
open Solution

#if VIOLATION
let rejected = deployment "shop" { env "LOG" "info" }
#else
let allowed = service "api" { env "LOG" "info" }
#endif
