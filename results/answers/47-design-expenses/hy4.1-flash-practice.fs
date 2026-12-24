module Solution

open System
open Given

let private isAsciiDigit (c: char) = c >= '0' && c <= '9'
let private isAsciiUpperLetter (c: char) = c >= 'A' && c <= 'Z'

let private hasAsciiDigits minLength maxLength (text: string) =
    not (isNull text)
    && text.Length >= minLength
    && text.Length <= maxLength
    && text |> Seq.forall isAsciiDigit

let private parseDigits (text: string) : decimal =
    text
    |> Seq.fold (fun acc c -> acc * 10m + decimal (int c - int '0')) 0m

let private tryParseAmount (text: string) : decimal option =
    if isNull text then
        None
    else
        match text.IndexOf('.') with
        | -1 ->
            if hasAsciiDigits 1 6 text then
                let amount = parseDigits text
                if amount > 0m then Some amount else None
            else
                None
        | dot ->
            let whole = text.Substring(0, dot)
            let fraction = text.Substring(dot + 1)
            if hasAsciiDigits 1 6 whole && hasAsciiDigits 2 2 fraction then
                let amount = parseDigits whole + parseDigits fraction / 100m
                if amount > 0m then Some amount else None
            else
                None

type AccountNumber = private AccountNumberValue of string

module AccountNumber =
    let create (text: string) : Result<AccountNumber, string> =
        if hasAsciiDigits 8 8 text then
            Ok (AccountNumberValue text)
        else
            Error "Account number must be exactly 8 ASCII digits."

    let value (AccountNumberValue text) = text

type Currency = private CurrencyCode of string

module Currency =
    let create (text: string) : Result<Currency, string> =
        if not (isNull text)
           && text.Length = 3
           && text |> Seq.forall isAsciiUpperLetter then
            Ok (CurrencyCode text)
        else
            Error "Currency must be exactly 3 uppercase ASCII letters."

    let value (CurrencyCode text) = text

type CheckedClaim =
    private
        { CheckedAccount: AccountNumber
          CheckedItems: (decimal * Currency) list }

type ConvertedClaim =
    private
        { ConvertedAccount: AccountNumber
          ConvertedItems: decimal list }

type ClaimError =
    | InvalidForm of FormProblem list
    | UnknownCurrencies of Currency list
    | PaymentRefused of reason: string

let check (form: ClaimForm) : Result<CheckedClaim, FormProblem list> =
    let accountResult = AccountNumber.create form.Account

    let accountProblem =
        match accountResult with
        | Ok _ -> None
        | Error _ -> Some InvalidAccount

    let itemResults =
        form.Items
        |> List.mapi (fun index item ->
            let itemNumber = index + 1
            let amountResult = tryParseAmount item.Amount
            let currencyResult = Currency.create item.Currency

            let problems = [
                match amountResult with
                | None -> yield InvalidAmount itemNumber
                | Some _ -> ()

                match currencyResult with
                | Error _ -> yield InvalidCurrency itemNumber
                | Ok _ -> ()
            ]

            let checkedItem =
                match amountResult, currencyResult with
                | Some amount, Ok currency -> Some (amount, currency)
                | _ -> None

            problems, checkedItem)

    let problems = [
        yield! Option.toList accountProblem

        if List.isEmpty form.Items then
            yield NoItems

        for itemProblems, _ in itemResults do
            yield! itemProblems
    ]

    match problems with
    | _ :: _ -> Error problems
    | [] ->
        match accountResult with
        | Ok account ->
            let items = itemResults |> List.choose (fun (_, checkedItem) -> checkedItem)
            Ok { CheckedAccount = account; CheckedItems = items }
        | Error _ -> Error [ InvalidAccount ]

let convert (rates: Map<Currency, decimal>) (claim: CheckedClaim) : Result<ConvertedClaim, Currency list> =
    let missing =
        claim.CheckedItems
        |> List.map snd
        |> List.distinct
        |> List.filter (fun currency -> not (Map.containsKey currency rates))

    match missing with
    | _ :: _ -> Error missing
    | [] ->
        let items = [
            for amount, currency in claim.CheckedItems do
                yield amount * rates[currency]
        ]
        Ok { ConvertedAccount = claim.CheckedAccount; ConvertedItems = items }

let total (claim: ConvertedClaim) : decimal =
    claim.ConvertedItems
    |> List.sumBy (fun euros -> Math.Round(euros, 2, MidpointRounding.AwayFromZero))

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
                let amount = total converted
                let! payment = pay converted.ConvertedAccount amount

                match payment with
                | Ok number -> return Ok { Number = number; Total = amount }
                | Error reason -> return Error (PaymentRefused reason)
    }
