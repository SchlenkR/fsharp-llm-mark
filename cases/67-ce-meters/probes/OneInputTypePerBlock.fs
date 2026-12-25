module OneInputTypePerBlock

open Contract
open Solution

#if VIOLATION
let rejected =
    flow {
        let! used = usage
        let! name: string = input
        return used, name
    }
#else
let allowed =
    flow {
        let! used = usage
        let! reading: int = input
        return used, reading
    }
#endif
