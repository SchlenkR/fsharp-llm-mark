module Contract

open Given
open Solution

let rates (values: (string * decimal) list) : Map<Currency, decimal> =
    Map [
        for code, rate in values do
            match Currency.create code with
            | Ok currency -> currency, rate
            | Error _ -> invalidArg "values" code
    ]

let preview (rates: Map<Currency, decimal>) (form: ClaimForm) : decimal option =
    match check form with
    | Error _ -> None
    | Ok claim ->
        match convert rates claim with
        | Error _ -> None
        | Ok converted -> Some (total converted)

let send
    (loadRates: Async<Map<Currency, decimal>>)
    (pay: AccountNumber -> decimal -> Async<Result<string, string>>)
    (form: ClaimForm)
    : Async<Result<Receipt, ClaimError>> =
    submit loadRates pay form
