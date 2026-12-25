module Solution

open System
open Given

let private isAsciiDigit (c: char) = c >= '0' && c <= '9'
let private isAsciiUpperLetter (c: char) = c >= 'A' && c <= 'Z'
let private digitValue (c: char) = int c - int '0'

let private isValidAccountText (text: string) =
    if isNull text || text.Length <> 8 then
        false
    else
        let rec loop i =
            i = text.Length || (isAsciiDigit (text.[i]) && loop (i + 1))
        loop 0

let private isValidCurrencyText (text: string) =
    if isNull text || text.Length <> 3 then
        false
    else
        let rec loop i =
            i = text.Length || (isAsciiUpperLetter (text.[i]) && loop (i + 1))
        loop 0

let private tryParseAmount (text: string) : decimal option =
    if isNull text then
        None
    else
        let length = text.Length

        let rec parseInteger index acc =
            if index = length || not (isAsciiDigit (text.[index])) then
                Some (acc, index)
            elif index >= 6 then
                None
            else
                parseInteger (index + 1) (acc * 10M + decimal (digitValue (text.[index])))

        match parseInteger 0 0M with
        | None -> None
        | Some (integerValue, dotIndex) ->
            if dotIndex = 0 then
                None
            elif dotIndex = length then
                if integerValue > 0M then Some integerValue else None
            elif text.[dotIndex] <> '.' then
                None
            else
                let fractionStart = dotIndex + 1

                if length - fractionStart <> 2 then
                    None
                else
                    let first = text.[fractionStart]
                    let second = text.[fractionStart + 1]

                    if not (isAsciiDigit first && isAsciiDigit second) then
                        None
                    else
                        let cents =
                            decimal (digitValue first) * 10M + decimal (digitValue second)

                        let amount = integerValue * 100M + cents

                        if amount > 0M then Some (amount / 100M) else None

type AccountNumber = private { AccountText: string }

module AccountNumber =
    let create (text: string) : Result<AccountNumber, string> =
        if isValidAccountText text then
            Ok { AccountText = text }
        else
            Error "Invalid account number"

    let value (account: AccountNumber) : string = account.AccountText

type Currency = private { Code: string }

module Currency =
    let create (text: string) : Result<Currency, string> =
        if isValidCurrencyText text then
            Ok { Code = text }
        else
            Error "Invalid currency"

    let value (currency: Currency) : string = currency.Code

type CheckedClaim = private { CheckedAccount: AccountNumber; CheckedItems: (decimal * Currency) list }
type ConvertedClaim = private { ConvertedAccount: AccountNumber; ConvertedItems: decimal list }

type ClaimError =
    | InvalidForm of FormProblem list
    | UnknownCurrencies of Currency list
    | PaymentRefused of reason: string

let check (form: ClaimForm) : Result<CheckedClaim, FormProblem list> =
    let accountResult = AccountNumber.create form.Account

    let accountProblems =
        match accountResult with
        | Ok _ -> []
        | Error _ -> [ InvalidAccount ]

    let itemResults =
        form.Items
        |> List.mapi (fun index item ->
            let itemNumber = index + 1
            let amountResult = tryParseAmount item.Amount
            let currencyResult = Currency.create item.Currency

            let amountProblems =
                match amountResult with
                | Some _ -> []
                | None -> [ InvalidAmount itemNumber ]

            let currencyProblems =
                match currencyResult with
                | Ok _ -> []
                | Error _ -> [ InvalidCurrency itemNumber ]

            match amountResult, currencyResult with
            | Some amount, Ok currency -> Ok (amount, currency)
            | _ -> Error (amountProblems @ currencyProblems))

    let noItemsProblems =
        if List.isEmpty form.Items then [ NoItems ] else []

    let itemProblems =
        itemResults
        |> List.collect (function
            | Ok _ -> []
            | Error problems -> problems)

    let problems = accountProblems @ noItemsProblems @ itemProblems

    if List.isEmpty problems then
        match accountResult with
        | Ok account ->
            let checkedItems =
                itemResults
                |> List.choose (function
                    | Ok checkedItem -> Some checkedItem
                    | Error _ -> None)

            Ok ({ CheckedAccount = account; CheckedItems = checkedItems } : CheckedClaim)
        | Error _ -> Error problems
    else
        Error problems

let convert
    (rates: Map<Currency, decimal>)
    (claim: CheckedClaim)
    : Result<ConvertedClaim, Currency list> =
    let unknownRev, _seen =
        claim.CheckedItems
        |> List.fold
            (fun (unknownRev, seen) (_, currency) ->
                if Map.containsKey currency rates || Set.contains currency seen then
                    unknownRev, seen
                else
                    currency :: unknownRev, Set.add currency seen)
            ([], Set.empty<Currency>)

    match List.rev unknownRev with
    | [] ->
        let convertedItems =
            claim.CheckedItems
            |> List.map (fun (amount, currency) -> amount * rates.[currency])

        Ok ({ ConvertedAccount = claim.CheckedAccount; ConvertedItems = convertedItems } : ConvertedClaim)
    | unknown -> Error unknown

let total (claim: ConvertedClaim) : decimal =
    claim.ConvertedItems
    |> List.sumBy (fun amountEur ->
        Math.Round(amountEur, 2, MidpointRounding.AwayFromZero))

let submit
    (loadRates: Async<Map<Currency, decimal>>)
    (pay: AccountNumber -> decimal -> Async<Result<string, string>>)
    (form: ClaimForm)
    : Async<Result<Receipt, ClaimError>> =
    async {
        match check form with
        | Error problems -> return Error (InvalidForm problems)
        | Ok checkedClaim ->
            let! rates = loadRates

            match convert rates checkedClaim with
            | Error unknown -> return Error (UnknownCurrencies unknown)
            | Ok convertedClaim ->
                let amount = total convertedClaim
                let! paymentResult = pay checkedClaim.CheckedAccount amount

                match paymentResult with
                | Ok number -> return Ok ({ Number = number; Total = amount } : Receipt)
                | Error reason -> return Error (PaymentRefused reason)
    }
