module ConvertNeedsCheck

open Given
open Solution

let run (form: ClaimForm) (rates: Map<Currency, decimal>) =
#if VIOLATION
    convert rates form |> Result.isOk
#else
    match check form with
    | Ok claim -> convert rates claim |> Result.isOk
    | Error _ -> false
#endif
