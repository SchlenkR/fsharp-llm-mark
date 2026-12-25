module Solution

open Given
open System

// ----------------------------------------------------------------------------
// Character checks
// ----------------------------------------------------------------------------

let private isAsciiDigit (character: char) =
    '0' <= character && character <= '9'

let private isAsciiUpperLetter (character: char) =
    'A' <= character && character <= 'Z'

/// Checks that the text is a run of at least `least` and at most `greatest`
/// ASCII digits.
let private isDigitRun (least: int) (greatest: int) (text: string) =
    let length = text.Length
    least <= length && length <= greatest && Seq.forall isAsciiDigit text

/// Checks that the text is exactly the given number of ASCII digits.
let private isDigits (count: int) (text: string) =
    isDigitRun count count text

/// Checks that the text is exactly the given number of letters A to Z.
let private isUpperLetters (count: int) (text: string) =
    text.Length = count && Seq.forall isAsciiUpperLetter text

// ----------------------------------------------------------------------------
// Account numbers
// ----------------------------------------------------------------------------

type AccountNumber = private AccountNumber of string

let private makeAccountNumber (text: string) : AccountNumber =
    AccountNumber text

let private accountNumberText (account: AccountNumber) : string =
    match account with
    | AccountNumber text -> text

module AccountNumber =

    /// Returns the text of the account number.
    let value (account: AccountNumber) : string =
        accountNumberText account

// ----------------------------------------------------------------------------
// Currencies
// ----------------------------------------------------------------------------

type Currency = private Currency of string

let private makeCurrency (code: string) : Currency =
    Currency code

let private currencyCode (currency: Currency) : string =
    match currency with
    | Currency code -> code

module Currency =

    /// Creates the currency for a code of exactly three letters A to Z, or
    /// fails with a reason.
    let create (code: string) : Result<Currency, string> =
        if isUpperLetters 3 code then
            Ok (makeCurrency code)
        else
            Error "A currency must be exactly three letters A to Z."

    /// Returns the code of the currency.
    let value (currency: Currency) : string =
        currencyCode currency

// ----------------------------------------------------------------------------
// Claims
// ----------------------------------------------------------------------------

/// A claim form whose account and whose item amounts and currencies have all
/// been checked. The items are pairs of an amount and its currency.
type CheckedClaim = private CheckedClaim of AccountNumber * (decimal * Currency) list

/// A checked claim whose item amounts have been converted to euros.
type ConvertedClaim = private ConvertedClaim of AccountNumber * decimal list

/// Why a claim could not be submitted.
type ClaimError =
    | InvalidForm of FormProblem list
    | UnknownCurrencies of Currency list
    | PaymentRefused of reason: string

// ----------------------------------------------------------------------------
// Amounts
// ----------------------------------------------------------------------------

/// The value of a run of digits.
let private digitsToDecimal (digits: string) : decimal =
    digits
    |> Seq.fold (fun value character -> value * 10m + decimal (int character - int '0')) 0m

/// Parses an amount of one to six ASCII digits, optionally followed by a point
/// and exactly two more digits, that is greater than zero.
let private tryParseAmount (text: string) : decimal option =
    let parsed =
        match text.Split('.') with
        | [| whole |] when isDigitRun 1 6 whole ->
            Some (digitsToDecimal whole)
        | [| whole; fraction |] when isDigitRun 1 6 whole && isDigits 2 fraction ->
            Some (digitsToDecimal whole + digitsToDecimal fraction / 100m)
        | _ -> None
    parsed |> Option.filter (fun amount -> amount > 0m)

// ----------------------------------------------------------------------------
// Checking
// ----------------------------------------------------------------------------

/// Collects the values of all results if every one of them succeeds, or
/// otherwise all of their problems, in order.
let private collectResults
    (results: Result<'Value, 'Problem list> list)
    : Result<'Value list, 'Problem list> =
    let folder (values, problems) result =
        match result with
        | Ok value -> (value :: values, problems)
        | Error problem -> (values, problems @ problem)
    let values, problems = List.fold folder ([], []) results
    if List.isEmpty problems then Ok (List.rev values) else Error problems

/// Checks a claim form and returns the checked claim, or all problems of the
/// form in the order of the form: the account first, then item by item, and
/// within an item the amount before the currency. Items are numbered from 1.
let check (form: ClaimForm) : Result<CheckedClaim, FormProblem list> =
    let accountResult =
        if isDigits 8 form.Account then
            Ok (makeAccountNumber form.Account)
        else
            Error InvalidAccount
    let itemResults =
        form.Items
        |> List.mapi (fun index item ->
            let number = index + 1
            let amountResult =
                match tryParseAmount item.Amount with
                | Some amount -> Ok amount
                | None -> Error (InvalidAmount number)
            let currencyResult =
                Currency.create item.Currency
                |> Result.mapError (fun _ -> InvalidCurrency number)
            match amountResult, currencyResult with
            | Ok amount, Ok currency -> Ok (amount, currency)
            | Error problem, Ok _ -> Error [ problem ]
            | Ok _, Error problem -> Error [ problem ]
            | Error problem1, Error problem2 -> Error [ problem1; problem2 ])
        |> collectResults
    let noItemsProblems =
        if List.isEmpty form.Items then [ NoItems ] else []
    match accountResult, itemResults with
    | Ok account, Ok items when not (List.isEmpty items) ->
        Ok (CheckedClaim (account, items))
    | Error problem, Ok _ ->
        Error (problem :: noItemsProblems)
    | Ok _, Error problems ->
        Error problems
    | Error problem, Error problems ->
        Error (problem :: problems)
    | Ok _, Ok _ ->
        Error noItemsProblems

// ----------------------------------------------------------------------------
// Converting
// ----------------------------------------------------------------------------

/// Converts a checked claim to euros with the given rates, which say how many
/// euros one unit of each currency is worth, or returns all currencies of the
/// claim without a rate, each once, in the order of the form.
let convert
    (rates: Map<Currency, decimal>)
    (claim: CheckedClaim)
    : Result<ConvertedClaim, Currency list> =
    let (CheckedClaim (account, items)) = claim
    let missingCurrencies =
        items
        |> List.map snd
        |> List.filter (fun currency -> not (Map.containsKey currency rates))
        |> List.distinct
    if List.isEmpty missingCurrencies then
        let amounts =
            items
            |> List.map (fun (amount, currency) -> amount * Map.find currency rates)
        Ok (ConvertedClaim (account, amounts))
    else
        Error missingCurrencies

// ----------------------------------------------------------------------------
// Totals
// ----------------------------------------------------------------------------

/// Sums the euro amounts of a converted claim, rounding each item to two
/// decimals, a half away from zero, before adding.
let total (claim: ConvertedClaim) : decimal =
    let (ConvertedClaim (_, amounts)) = claim
    amounts
    |> List.sumBy (fun amount -> Math.Round(amount, 2, MidpointRounding.AwayFromZero))

// ----------------------------------------------------------------------------
// Submitting
// ----------------------------------------------------------------------------

/// Checks the form, loads the exchange rates once, converts the amounts and
/// pays the total to the account of the claim. Nothing happens until the
/// returned asynchronous workflow is started: the rates are loaded only for a
/// valid form, and payment is attempted only when every amount could be
/// converted.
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
            let (CheckedClaim (account, _)) = claim
            let! rates = loadRates
            match convert rates claim with
            | Error missingCurrencies ->
                return Error (UnknownCurrencies missingCurrencies)
            | Ok converted ->
                let amount = total converted
                let! payment = pay account amount
                match payment with
                | Ok number ->
                    return Ok { Number = number; Total = amount }
                | Error reason ->
                    return Error (PaymentRefused reason)
    }
