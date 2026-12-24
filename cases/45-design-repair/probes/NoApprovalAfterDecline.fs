module NoApprovalAfterDecline

open Solution

#if VIOLATION
let result = Repair.accept "a" |> Repair.quote 1m |> Repair.decline "no" |> Repair.approve
#else
let result = Repair.accept "a" |> Repair.quote 1m |> Repair.approve
#endif
