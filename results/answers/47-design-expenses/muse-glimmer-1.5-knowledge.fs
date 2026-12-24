module Solution

open Given

type AccountNumber = private AccountNumber of string

module AccountNumber =
    let value (AccountNumber v) = v

type Currency = private Currency of string

module Currency =
    let value (Currency v) = v

    let create (text: string) : Result<Currency, string> =
        if String.length text = 3 && text |> Seq.forall (fun c -> c >= 'A' && c <= 'Z') then
            Ok (Currency text)
        else
            Error "Invalid currency"

type CheckedClaim = private CheckedClaim of AccountNumber * (decimal * Currency) list

type ConvertedClaim = private ConvertedClaim of AccountNumber * decimal list

type ClaimError =
    | InvalidForm of FormProblem list
    | UnknownCurrencies of Currency list
    | PaymentRefused of reason: string

let private isAsciiDigit (c: char) = c >= '0' && c <= '9'

let private validAccount (text: string) =
    String.length text = 8 && text |> Seq.forall isAsciiDigit

let private parseAmount (text: string) : decimal option =
    let parts = text.Split('.')
    match parts with
    | [| intPart |] ->
        if intPart.Length >= 1 && intPart.Length <= 6 && intPart |> Seq.forall isAsciiDigit then
            match System.Decimal.TryParse(intPart, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture) with
            | true, value when value > 0m -> Some value
            | _ -> None
        else
            None
    | [| intPart; fracPart |] ->
        if intPart.Length >= 1 && intPart.Length <= 6 && intPart |> Seq.forall isAsciiDigit
           && fracPart.Length = 2 && fracPart |> Seq.forall isAsciiDigit then
            match System.Decimal.TryParse(text, System.Globalization.NumberStyles.AllowDecimalPoint, System.Globalization.CultureInfo.InvariantCulture) with
            | true, value when value > 0m -> Some value
            | _ -> None
        else
            None
    | _ -> None

let check (form: ClaimForm) : Result<CheckedClaim, FormProblem list> =
    let accountProblems =
        if validAccount form.Account then [] else [ InvalidAccount ]

    let itemProblems, parsedItems =
        form.Items
        |> List.indexed
        |> List.fold
            (fun (problems, items) (index, item) ->
                let n = index + 1
                let amountProblems, parsedAmount =
                    match parseAmount item.Amount with
                    | Some value -> [], Some value
                    | None -> [ InvalidAmount n ], None
                let currencyProblems, parsedCurrency =
                    match Currency.create item.Currency with
                    | Ok currency -> [], Some currency
                    | Error _ -> [ InvalidCurrency n ], None
                let problems' = problems @ amountProblems @ currencyProblems
                let items' =
                    match parsedAmount, parsedCurrency with
                    | Some amount, Some currency -> items @ [ (amount, currency) ]
                    | _ -> items
                problems', items')
            ([], [])

    let problems =
        accountProblems @ (if form.Items.IsEmpty then [ NoItems ] else itemProblems)

    if problems.IsEmpty then
        Ok (CheckedClaim (AccountNumber form.Account, parsedItems))
    else
        Error problems

let convert (rates: Map<Currency, decimal>) (claim: CheckedClaim) : Result<ConvertedClaim, Currency list> =
    let CheckedClaim (account, items) = claim
    let missing =
        items
        |> List.map snd
        |> List.filter (fun currency -> not (Map.containsKey currency rates))
        |> List.distinct

    if not missing.IsEmpty then
        Error missing
    else
        Ok (ConvertedClaim (account, items |> List.map (fun (amount, currency) -> amount * rates.[currency])))

let total (claim: ConvertedClaim) : decimal =
    let ConvertedClaim (_, amounts) = claim
    amounts
    |> List.map (fun amount -> System.Decimal.Round(amount, 2, MidpointRounding.AwayFromZero))
    |> List.sum

let submit
    (loadRates: Async<Map<Currency, decimal>>)
    (pay: AccountNumber -> decimal -> Async<Result<string, string>>)
    (form: ClaimForm)
    : Async<Result<Receipt, ClaimError>> =
    async {
        match check form with
        | Error problems -> return Error (InvalidForm problems)
        | Ok claim ->
            let! rates = loadRates
            match convert rates claim with
            | Error currencies -> return Error (UnknownCurrencies currencies)
            | Ok converted ->
                let CheckedClaim (account, _) = claim
                let amount = total converted
                let! payment = pay account amount
                match payment with
                | Ok number -> return Ok { Number = number; Total = amount }
                | Error reason -> return Error (PaymentRefused reason)
    }
