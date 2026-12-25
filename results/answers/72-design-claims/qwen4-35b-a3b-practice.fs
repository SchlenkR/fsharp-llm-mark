module Solution

// The path of an expense claim from the web form to the payment, in three steps:
// check the form, convert the amounts to euros and total them, pay.

open System
open System.Globalization
open Given

/// True when the text holds one or more ASCII digits and nothing else.
let private isDigits (text: string) =
    text.Length > 0 && text.ToCharArray() |> Array.forall (fun c -> c >= '0' && c <= '9')

/// True when the text is exactly three letters from A to Z.
let private isCurrencyCode (text: string) =
    text.Length = 3 && text.ToCharArray() |> Array.forall (fun c -> c >= 'A' && c <= 'Z')

/// Reads an amount: one to six ASCII digits, optionally followed by a point and exactly two digits.
let private parseAmount (text: string) : decimal option =
    let wellShaped =
        match text.Split '.' with
        | [| whole |] -> isDigits whole && whole.Length <= 6
        | [| whole; fraction |] -> isDigits whole && whole.Length <= 6 && isDigits fraction && fraction.Length = 2
        | _ -> false

    if not wellShaped then
        None
    else
        match Decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture) with
        | true, amount -> Some amount
        | _ -> None

/// A bank account number: exactly eight ASCII digits.
type AccountNumber = private | AccountNumber of text: string

module AccountNumber =

    /// Creates an account number from its text, which must be exactly eight ASCII digits.
    let create (text: string) : Result<AccountNumber, string> =
        if text.Length = 8 && isDigits text then
            Ok(AccountNumber text)
        else
            Error "an account number is exactly eight ASCII digits"

    /// The account number as text.
    let value (AccountNumber text) = text

/// A currency: exactly three letters from A to Z.
type Currency = private | Currency of text: string

module Currency =

    /// Creates a currency from its text, which must be exactly three letters from A to Z.
    let create (text: string) : Result<Currency, string> =
        if isCurrencyCode text then
            Ok(Currency text)
        else
            Error "a currency is exactly three letters from A to Z"

    /// The currency as text.
    let value (Currency text) = text

/// An item of a checked claim: an amount greater than zero, in a currency.
type CheckedItem = private | CheckedItem of amount: decimal * currency: Currency

/// A claim that passed the checks of the form.
type CheckedClaim = private | CheckedClaim of account: AccountNumber * items: CheckedItem list

/// A claim whose amounts are all expressed in euros.
type ConvertedClaim = private | ConvertedClaim of account: AccountNumber * items: decimal list

/// Joins two results, keeping the problems of both in the order they are given.
let private both (first: Result<'A, 'P list>) (second: Result<'B, 'P list>) : Result<'A * 'B, 'P list> =
    match first, second with
    | Ok firstValue, Ok secondValue -> Ok(firstValue, secondValue)
    | Error firstProblems, Error secondProblems -> Error(firstProblems @ secondProblems)
    | Error firstProblems, Ok _ -> Error firstProblems
    | Ok _, Error secondProblems -> Error secondProblems

/// Gathers the results of every item, keeping every problem in the order of the form.
let private sequenceResults (results: Result<'T, 'E list> list) : Result<'T list, 'E list> =
    let values, problems =
        results
        |> List.fold
            (fun (values, problems) result ->
                match result with
                | Ok value -> value :: values, problems
                | Error itemProblems -> values, problems @ itemProblems)
            ([], [])

    match problems with
    | [] -> Ok(List.rev values)
    | problems -> Error problems

/// Checks one item of the form; the number is the position of the item in the form, starting at 1.
let private checkItem (number: int) (item: ItemForm) : Result<CheckedItem, FormProblem list> =
    let amount =
        match parseAmount item.Amount with
        | Some amount when amount > 0m -> Ok amount
        | _ -> Error [ InvalidAmount number ]

    let currency =
        match Currency.create item.Currency with
        | Ok currency -> Ok currency
        | Error _ -> Error [ InvalidCurrency number ]

    match both amount currency with
    | Ok(amount, currency) -> Ok(CheckedItem(amount, currency))
    | Error problems -> Error problems

/// Checks a claim form. Every problem is reported, the account first, then the items in the
/// order of the form, within an item the amount before the currency.
let check (form: ClaimForm) : Result<CheckedClaim, FormProblem list> =
    let account =
        match AccountNumber.create form.Account with
        | Ok account -> Ok account
        | Error _ -> Error [ InvalidAccount ]

    let items =
        match form.Items with
        | [] -> Error [ NoItems ]
        | items -> items |> List.mapi (fun position item -> checkItem (position + 1) item) |> sequenceResults

    match both account items with
    | Ok(account, items) -> Ok(CheckedClaim(account, items))
    | Error problems -> Error problems

/// Converts every amount of a checked claim to euros; a rate says how many euros one unit is
/// worth, so EUR needs a rate like any other currency. The error holds every currency without
/// a rate once, in the order of the form.
let convert (rates: Map<Currency, decimal>) (claim: CheckedClaim) : Result<ConvertedClaim, Currency list> =
    let rateOf (currency: Currency) = Map.tryFind currency rates

    match claim with
    | CheckedClaim(account, items) ->
        let missing =
            items
            |> List.map (fun (CheckedItem(_, currency)) -> currency)
            |> List.filter (rateOf >> Option.isNone)
            |> List.distinct

        match missing with
        | [] ->
            Ok(
                ConvertedClaim(
                    account,
                    items
                    |> List.map (fun (CheckedItem(amount, currency)) -> amount * Map.find currency rates)
                )
            )
        | missing -> Error missing

/// The total of a converted claim in euros: every item is rounded to two decimals, a half away
/// from zero, before the items are added.
let total (claim: ConvertedClaim) : decimal =
    match claim with
    | ConvertedClaim(_, items) ->
        items |> List.sumBy (fun amount -> Math.Round(amount, 2, MidpointRounding.AwayFromZero))

/// Why a claim could not be paid.
type ClaimError =
    | InvalidForm of FormProblem list
    | UnknownCurrencies of Currency list
    | PaymentRefused of reason: string

/// Walks the whole path: check the form, load the rates, convert the amounts, pay.
/// The rates are loaded once and only for a valid form; the claim is paid once and only when
/// every amount could be converted. Nothing happens before the returned async is started.
let submit
    (loadRates: Async<Map<Currency, decimal>>)
    (pay: AccountNumber -> decimal -> Async<Result<string, string>>)
    (form: ClaimForm)
    : Async<Result<Receipt, ClaimError>>
    =
    async {
        match check form with
        | Error problems -> return Error(InvalidForm problems)
        | Ok claim ->
            let! rates = loadRates

            match convert rates claim with
            | Error unknown -> return Error(UnknownCurrencies unknown)
            | Ok converted ->
                match converted with
                | ConvertedClaim(account, _) ->
                    let sum = total converted

                    let! payment = pay account sum

                    match payment with
                    | Ok number -> return Ok { Number = number; Total = sum }
                    | Error reason -> return Error(PaymentRefused reason)
    }
