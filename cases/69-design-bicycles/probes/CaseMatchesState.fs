module CaseMatchesState

open Solution

#if VIOLATION
let result = Finished (Repair.accept "a" |> Repair.quote 1m |> Repair.approve)
#else
let result = Approved (Repair.accept "a" |> Repair.quote 1m |> Repair.approve)
#endif
