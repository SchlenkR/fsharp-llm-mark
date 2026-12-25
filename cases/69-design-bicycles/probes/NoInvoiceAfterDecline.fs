module NoInvoiceAfterDecline

open Solution

#if VIOLATION
let result = Repair.accept "a" |> Repair.quote 1m |> Repair.decline "no" |> Repair.invoice
#else
let result = Repair.accept "a" |> Repair.quote 1m |> Repair.approve |> Repair.finish "done" |> Repair.invoice
#endif
