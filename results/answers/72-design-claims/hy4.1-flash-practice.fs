module Solution

open System
open Given

type AccountNumber = private AccountNumber of string

module AccountNumber =
    let value (AccountNumber number) = number

type Currency = private Currency of string

module Currency =
    let value (Currency code) = code

    let create (code: string) : Result<Currency, string> =
        let isValidCode (text: string) =
            not (isNull text)
            && text.Length = 3
            && text |> Seq.forall (fun c -> c >= 'A' && c <= 'Z')

        if isValidCode code then Ok (Currency code)
        else Error "Invalid currency code"

type CheckedItem = private CheckedItem of decimal * Currency

type CheckedClaim = private CheckedClaim of AccountNumber * CheckedItem list

type ConvertedItem = private ConvertedItem of decimal

type ConvertedClaim = private ConvertedClaim of AccountNumber * ConvertedItem list

type ClaimError =
    | InvalidForm of FormProblem list
    | UnknownCurrencies of Currency list
    | PaymentRefused of reason: string

let private isAsciiDigit (c: char) = c >= '0' && c <= '9'

let private digitValue (c: char) = int c - int '0'

let private isValidAccount (text: string) =
    not (isNull text) && text.Length = 8 && (text |> Seq.forall isAsciiDigit)

let private tryParseAmount (text: string) : decimal option =
    if isNull text then
        None
    else
        let length = text.Length
        let mutable index = 0
        let mutable whole = 0L

        while index < length && index < 7 && isAsciiDigit text[index] do
            whole <- whole * 10L + int64 (digitValue text[index])
            index <- index + 1

        if index = 0 || index > 6 then
            None
        else
            let mutable cents = whole * 100L

            if index = length then
                if cents > 0L then Some(decimal cents / 100m) else None
            elif text[index] = '.'
                 && length = index + 3
                 && isAsciiDigit text[index + 1]
                 && isAsciiDigit text[index + 2] then
                cents <-
                    cents
                    + int64 (digitValue text[index + 1]) * 10L
                    + int64 (digitValue text[index + 2])

                if cents > 0L then Some(decimal cents / 100m) else None
            else
                None

let check (form: ClaimForm) : Result<CheckedClaim, FormProblem list> =
    let mutable problemsRev = []
    let mutable checkedItemsRev = []

    form.Items
    |> List.iteri (fun index item ->
        let itemNumber = index + 1

        match tryParseAmount item.Amount with
        | None ->
            problemsRev <- InvalidAmount itemNumber :: problemsRev

            match Currency.create item.Currency with
            | Error _ -> problemsRev <- InvalidCurrency itemNumber :: problemsRev
            | Ok _ -> ()
        | Some amount ->
            match Currency.create item.Currency with
            | Error _ -> problemsRev <- InvalidCurrency itemNumber :: problemsRev
            | Ok currency -> checkedItemsRev <- CheckedItem(amount, currency) :: checkedItemsRev)

    let accountProblem =
        if isValidAccount form.Account then None else Some InvalidAccount

    let noItemsProblem =
        if List.isEmpty form.Items then Some NoItems else None

    let itemProblems = List.rev problemsRev

    match accountProblem, noItemsProblem, itemProblems with
    | None, None, [] ->
        Ok(CheckedClaim(AccountNumber form.Account, List.rev checkedItemsRev))
    | _ ->
        let problems =
            [ match accountProblem with
              | Some problem -> yield problem
              | None -> ()

              match noItemsProblem with
              | Some problem -> yield problem
              | None -> ()

              yield! itemProblems ]

        Error problems

let convert
    (rates: Map<Currency, decimal>)
    (claim: CheckedClaim)
    : Result<ConvertedClaim, Currency list> =
    let (CheckedClaim(account, checkedItems)) = claim
    let mutable missingRev = []
    let mutable seen = Set.empty<Currency>

    let convertedItemsRev =
        [ for (CheckedItem(amount, currency)) in checkedItems do
            match Map.tryFind currency rates with
            | None ->
                if not (seen.Contains currency) then
                    seen <- seen.Add currency
                    missingRev <- currency :: missingRev
            | Some rate ->
                let euros = Math.Round(amount * rate, 2, MidpointRounding.AwayFromZero)
                yield ConvertedItem euros ]

    match List.rev missingRev with
    | [] -> Ok(ConvertedClaim(account, List.rev convertedItemsRev))
    | missing -> Error missing

let total (claim: ConvertedClaim) : decimal =
    let (ConvertedClaim(_, items)) = claim
    items |> List.sumBy (fun (ConvertedItem amount) -> amount)

let submit
    (loadRates: Async<Map<Currency, decimal>>)
    (pay: AccountNumber -> decimal -> Async<Result<string, string>>)
    (form: ClaimForm)
    : Async<Result<Receipt, ClaimError>> =
    async {
        match check form with
        | Error problems -> return Error(InvalidForm problems)
        | Ok claim ->
            let! rates = loadRates

            match convert rates claim with
            | Error missing -> return Error(UnknownCurrencies missing)
            | Ok converted ->
                let (CheckedClaim(account, _)) = claim
                let amount = total converted
                let! payment = pay account amount

                match payment with
                | Ok number -> return Ok { Number = number; Total = amount }
                | Error reason -> return Error(PaymentRefused reason)
    }
