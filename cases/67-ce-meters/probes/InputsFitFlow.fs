module InputsFitFlow

open Contract
open Solution

#if VIOLATION
let rejected = run usage ["1200"; "1500"]
#else
let allowed = run usage [1200; 1500]
#endif
