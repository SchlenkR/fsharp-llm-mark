module Solution

open System
open System.Text.RegularExpressions
open Given

[<StructuralEquality; StructuralComparison>]
type AccountNumber =
    private
    | AccountNumber of value: string

    member this.Value =
        match this with
        | AccountNumber v -> v

[<StructuralEquality; StructuralComparison>]
type Currency =
    private
    | Currency of value: string

    member this.Value =
        match this with
        | Currency v -> v

    static member create (text: string) : Result<Currency, string> =
        if Regex.IsMatch(text, "^[A-Z]{3}$") then Ok (Currency text)
        else Error (sprintf "Invalid currency: %s" text)

type Item = {
    Amount: decimal
    Currency: Currency
}

type Claim = {
    Account: AccountNumber
    Items: Item list
}

type ConvertedClaim = {
    Account: AccountNumber
    Items: decimal list
}

let private accountPattern = Regex(@"^\d{8}$")
let private amountPattern = Regex(@"^\d{1,6}(\.\d{2})?$")
let private currencyPattern = Regex(@"^[A-Z]{3}$")

let check (form: ClaimForm) : Result<Claim, FormProblem list> =
    let problems = ResizeArray<FormProblem>()

    if not (accountPattern.IsMatch form.Account) then
        problems.Add InvalidAccount

    if form.Items.IsEmpty then
        problems.Add NoItems

    form.Items
    |> List.iteri (fun index item ->
        let number = index + 1
        if not (amountPattern.IsMatch item.Amount) || Decimal.Parse(item.Amount, Globalization.CultureInfo.InvariantCulture) <= 0m then
            problems.Add (InvalidAmount number)
        if not (currencyPattern.IsMatch item.Currency) then
            problems.Add (InvalidCurrency number))

    if problems.Count > 0 then Error (List.ofSeq problems)
    else
        Ok {
            Account = AccountNumber form.Account
            Items = [
                for item in form.Items ->
                    { Amount = Decimal.Parse(item.Amount, Globalization.CultureInfo.InvariantCulture)
                      Currency = Currency item.Currency }
            ]
        }

let convert (rates: Map<Currency, decimal>) (claim: Claim) : Result<ConvertedClaim, Currency list> =
    let missing =
        claim.Items
        |> List.map (fun item -> item.Currency)
        |> List.distinct
        |> List.filter (fun currency -> not (rates.ContainsKey currency))

    if not missing.IsEmpty then Error missing
    else
        Ok {
            Account = claim.Account
            Items = [ for item in claim.Items -> item.Amount * rates[item.Currency] ]
        }

let total (converted: ConvertedClaim) : decimal =
    converted.Items
    |> List.sumBy (fun amount -> Math.Round(amount, 2, MidpointRounding.AwayFromZero))

type ClaimError =
    | InvalidForm of FormProblem list
    | UnknownCurrencies of Currency list
    | PaymentRefused of reason: string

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
            | Error missing -> return Error (UnknownCurrencies missing)
            | Ok converted ->
                let amount = total converted
                let! result = pay converted.Account amount
                match result with
                | Ok number -> return Ok { Number = number; Total = amount }
                | Error reason -> return Error (PaymentRefused reason)
    }
