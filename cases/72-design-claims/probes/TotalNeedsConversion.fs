module TotalNeedsConversion

open Given
open Solution

let run (form: ClaimForm) (rates: Map<Currency, decimal>) =
    match check form with
    | Error _ -> 0m
    | Ok claim ->
#if VIOLATION
        total claim
#else
        match convert rates claim with
        | Ok converted -> total converted
        | Error _ -> 0m
#endif
