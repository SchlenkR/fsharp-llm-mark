module TextIsNoCurrency

open Given
open Solution

let run (form: ClaimForm) (rates: Map<Currency, decimal>) =
#if VIOLATION
    Map.tryFind form.Items.Head.Currency rates
#else
    Currency.create form.Items.Head.Currency
    |> Result.toOption
    |> Option.bind (fun currency -> Map.tryFind currency rates)
#endif
