module FinishNeedsApproval

open Solution

#if VIOLATION
let result = Repair.accept "a" |> Repair.quote 1m |> Repair.finish "done"
#else
let result = Repair.accept "a" |> Repair.quote 1m |> Repair.approve |> Repair.finish "done"
#endif
