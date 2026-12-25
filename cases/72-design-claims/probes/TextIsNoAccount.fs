module TextIsNoAccount

open Given
open Solution

let run (form: ClaimForm) (rates: Map<Currency, decimal>) =
#if VIOLATION
    ignore rates
    AccountNumber.value form.Account
#else
    ignore rates
    form.Account
#endif
