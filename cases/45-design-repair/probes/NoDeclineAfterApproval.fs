module NoDeclineAfterApproval

open Solution

#if VIOLATION
let result = Repair.accept "a" |> Repair.quote 1m |> Repair.approve |> Repair.decline "no"
#else
let result = Repair.accept "a" |> Repair.quote 1m |> Repair.decline "no"
#endif
