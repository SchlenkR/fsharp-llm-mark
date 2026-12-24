module Solution

open Given
open System
open System.Globalization
open System.Collections.Generic

type AccountNumber = private AccountNumber of string

module AccountNumber =
    let value (AccountNumber text) = text

    let create (text: string) : Result<AccountNumber, string> =
        if not (String.IsNullOrEmpty text)
           && text.Length = 8
           && text |> Seq.forall (fun c -> c >= '0' && c <= '9') then
            Ok (AccountNumber text)
        else
            Error "Account number must be exactly 8 ASCII digits."

type Currency = private Currency of string

module Currency =
    let value (Currency text) = text

    let create (text: string) : Result<Currency, string> =
        if not (String.IsNullOrEmpty text)
           && text.Length = 3
           && text |> Seq.forall (fun c -> c >= 'A' && c <= 'Z') then
            Ok (Currency text)
        else
            Error "Currency must be exactly 3 letters A to Z."

type CheckedItem = private CheckedItem of amount: decimal * currency: Currency

type CheckedClaim = private CheckedClaim of account: AccountNumber * items: CheckedItem list

type ConvertedClaim = private ConvertedClaim of account: AccountNumber * amounts: decimal list

type ClaimError =
    | InvalidForm of FormProblem list
    | UnknownCurrencies of Currency list
    | PaymentRefused of reason: string

let private isAsciiDigit c = c >= '0' && c <= '9'

let private tryParseAmount (text: string) : decimal option =
    if String.IsNullOrEmpty text then
        None
    else
        match text.Split([| '.' |]) with
        | [| whole |] ->
            if whole.Length >= 1
               && whole.Length <= 6
               && whole |> Seq.forall isAsciiDigit then
                let value = Decimal.Parse(whole, NumberStyles.None, CultureInfo.InvariantCulture)
                if value > 0m then Some value else None
            else
                None
        | [| whole; fraction |] ->
            if whole.Length >= 1
               && whole.Length <= 6
               && whole |> Seq.forall isAsciiDigit
               && fraction.Length = 2
               && fraction |> Seq.forall isAsciiDigit then
                let normalized = whole + "." + fraction
                let value = Decimal.Parse(normalized, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture)
                if value > 0m then Some value else None
            else
                None
        | _ -> None

let check (form: ClaimForm) : Result<CheckedClaim, FormProblem list> =
    let problems = ResizeArray<FormProblem>()
    let checkedItems = ResizeArray<CheckedItem>()

    let accountResult = AccountNumber.create form.Account
    match accountResult with
    | Error _ -> problems.Add InvalidAccount
    | Ok _ -> ()

    if form.Items.IsEmpty then
        problems.Add NoItems

    form.Items |> List.iteri (fun index item ->
        let itemNumber = index + 1

        let amountResult = tryParseAmount item.Amount
        match amountResult with
        | None -> problems.Add (InvalidAmount itemNumber)
        | Some _ -> ()

        let currencyResult = Currency.create item.Currency
        match currencyResult with
        | Error _ -> problems.Add (InvalidCurrency itemNumber)
        | Ok _ -> ()

        match accountResult, amountResult, currencyResult with
        | Ok _, Some amount, Ok currency ->
            checkedItems.Add (CheckedItem(amount, currency))
        | _ -> ())

    if problems.Count > 0 then
        Error (List.ofSeq problems)
    else
        match accountResult with
        | Ok account -> Ok (CheckedClaim(account, List.ofSeq checkedItems))
        | Error _ -> Error [ InvalidAccount ]

let convert (rates: Map<Currency, decimal>) (claim: CheckedClaim) : Result<ConvertedClaim, Currency list> =
    let (CheckedClaim(account, items)) = claim
    let unknown = ResizeArray<Currency>()
    let seen = HashSet<Currency>()
    let amounts = ResizeArray<decimal>()

    for CheckedItem(amount, currency) in items do
        match rates.TryFind currency with
        | Some rate -> amounts.Add(amount * rate)
        | None ->
            if seen.Add currency then
                unknown.Add currency

    if unknown.Count > 0 then
        Error (List.ofSeq unknown)
    else
        Ok (ConvertedClaim(account, List.ofSeq amounts))

let total (converted: ConvertedClaim) : decimal =
    let (ConvertedClaim(_, amounts)) = converted
    amounts
    |> List.sumBy (fun amount ->
        Decimal.Round(amount, 2, MidpointRounding.AwayFromZero))

let submit
    (loadRates: Async<Map<Currency, decimal>>)
    (pay: AccountNumber -> decimal -> Async<Result<string, string>>)
    (form: ClaimForm)
    : Async<Result<Receipt, ClaimError>> =
    async {
        match check form with
        | Error problems ->
            return Error (InvalidForm problems)
        | Ok claim ->
            let! rates = loadRates

            match convert rates claim with
            | Error currencies ->
                return Error (UnknownCurrencies currencies)
            | Ok converted ->
                let amount = total converted
                let (ConvertedClaim(account, _)) = converted
                let! payment = pay account amount

                match payment with
                | Ok number ->
                    return Ok { Number = number; Total = amount }
                | Error reason ->
                    return Error (PaymentRefused reason)
    }
