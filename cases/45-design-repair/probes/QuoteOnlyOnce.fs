module QuoteOnlyOnce

open Solution

#if VIOLATION
let result = Repair.accept "a" |> Repair.quote 1m |> Repair.quote 2m
#else
let result = Repair.accept "a" |> Repair.quote 1m
#endif
