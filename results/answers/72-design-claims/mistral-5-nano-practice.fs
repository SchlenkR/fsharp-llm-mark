module Solution

open Given
open System

let private isAsciiDigit c = c >= '0' && c <= '9'
let private isAsciiUpperLetter c = c >= 'A' && c <= 'Z'

let private allCharacters (predicate: char -> bool) (text: string) start count =
    let rec loop offset =
        if offset = count then
            true
        else
            predicate text[start + offset] && loop (offset + 1)

    loop 0

let private isValidAccount (text: string) =
    not (String.IsNullOrEmpty text)
    && text.Length = 8
    && allCharacters isAsciiDigit text 0 8

let private isValidCurrency (text: string) =
    not (String.IsNullOrEmpty text)
    && text.Length = 3
    && allCharacters isAsciiUpperLetter text 0 3

let private digitsToDecimal (text: string) start count =
    let rec loop offset value =
        if offset = count then
            value
        else
            let digit = int text[start + offset] - int '0'
            loop (offset + 1) (value * 10m + decimal digit)

    loop 0 0m

/// Parses exactly the amount grammar accepted by the form. Parsing is done
/// manually so that it does not depend on the current culture.
let private tryParseAmount (text: string) : decimal option =
    if String.IsNullOrEmpty text then
        None
    else
        let point = text.IndexOf('.')
        let valid, wholeLength, fractionLength =
            if point < 0 then
                let length = text.Length
                length >= 1 && length <= 6
                && allCharacters isAsciiDigit text 0 length,
                length,
                0
            else
                let length = text.Length
                let wholeLength = point
                let fractionLength = length - point - 1
                point >= 1 && point <= 6 && fractionLength = 2
                && length = point + 3
                && allCharacters isAsciiDigit text 0 wholeLength
                && allCharacters isAsciiDigit text (point + 1) fractionLength,
                wholeLength,
                fractionLength

        if not valid then
            None
        else
            let whole = digitsToDecimal text 0 wholeLength
            let fraction =
                if fractionLength = 2 then
                    digitsToDecimal text (point + 1) 2
                else
                    0m
            let amount = whole + fraction / 100m
            if amount > 0m then Some amount else None

/// An account number, which can only be created after validation.
type AccountNumber = private AccountNumberValue of string

module AccountNumber =
    let value (AccountNumberValue text) : string = text

    let create (text: string) : Result<AccountNumber, string> =
        if isValidAccount text then
            Ok (AccountNumberValue text)
        else
            Error "An account number must contain exactly eight ASCII digits."

/// A currency code, which can only be created after validation.
type Currency = private CurrencyValue of string

module Currency =
    let value (CurrencyValue text) : string = text

    let create (text: string) : Result<Currency, string> =
        if isValidCurrency text then
            Ok (CurrencyValue text)
        else
            Error "A currency must contain exactly three ASCII letters A to Z."

/// The result of checking a form. Its representation is private so that only
/// check can produce a value of this type.
type CheckedClaim = private CheckedClaimValue of AccountNumber * (decimal * Currency) list

/// The result of converting a checked claim. Its representation is private so
/// that only convert can produce a value of this type.
type ConvertedClaim = private ConvertedClaimValue of AccountNumber * decimal list

type ClaimError =
    | InvalidForm of FormProblem list
    | UnknownCurrencies of Currency list
    | PaymentRefused of reason: string

let check (form: ClaimForm) : Result<CheckedClaim, FormProblem list> =
    let rec validateItems index remaining reversedProblems reversedItems =
        match remaining with
        | [] -> List.rev reversedProblems, List.rev reversedItems
        | item :: rest ->
            let amount = tryParseAmount item.Amount
            let currency = Currency.create item.Currency
            let currentProblems =
                (match amount with
                 | None -> [ InvalidAmount index ]
                 | Some _ -> [])
                @ (match currency with
                   | Error _ -> [ InvalidCurrency index ]
                   | Ok _ -> [])
            let reversedProblems = List.rev currentProblems @ reversedProblems
            let reversedItems =
                match amount, currency with
                | Some amount, Ok currency -> (amount, currency) :: reversedItems
                | _ -> reversedItems
            validateItems (index + 1) rest reversedProblems reversedItems

    let itemProblems, items = validateItems 1 form.Items [] []
    let problems =
        (if isValidAccount form.Account then [] else [ InvalidAccount ])
        @ (if List.isEmpty form.Items then [ NoItems ] else [])
        @ itemProblems

    if not problems.IsEmpty then
        Error problems
    else
        // If there are no problems, every item was valid and is in items.
        Ok (CheckedClaimValue (AccountNumberValue form.Account, items))

let convert (rates: Map<Currency, decimal>) (CheckedClaimValue (account, items)) :
        Result<ConvertedClaim, Currency list> =
    let rec missingCurrencies seen reversedMissing remaining =
        match remaining with
        | [] -> List.rev reversedMissing
        | (_, currency) :: rest ->
            if Set.contains currency seen || Map.containsKey currency rates then
                missingCurrencies (Set.add currency seen) reversedMissing rest
            else
                missingCurrencies (Set.add currency seen) (currency :: reversedMissing) rest

    let missing = missingCurrencies Set.empty [] items
    if not missing.IsEmpty then
        Error missing
    else
        let euros =
            items
            |> List.map (fun (amount, currency) -> amount * Map.find currency rates)
        Ok (ConvertedClaimValue (account, euros))

let total (ConvertedClaimValue (_, amounts)) : decimal =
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
        | Error problems -> return Error (InvalidForm problems)
        | Ok checkedClaim ->
            let! rates = loadRates
            match convert rates checkedClaim with
            | Error currencies -> return Error (UnknownCurrencies currencies)
            | Ok converted ->
                let paymentTotal = total converted
                let (ConvertedClaimValue (account, _)) = converted
                let! payment = pay account paymentTotal
                match payment with
                | Ok number ->
                    return Ok { Number = number; Total = paymentTotal }
                | Error reason ->
                    return Error (PaymentRefused reason)
    }
