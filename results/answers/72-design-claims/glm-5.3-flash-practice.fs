module Solution

open Given

let private isDigit (character: char) = character >= '0' && character <= '9'

let private isUpper (character: char) = character >= 'A' && character <= 'Z'

let private isDigits (text: string) =
    text.Length > 0 && Seq.forall isDigit text

/// A bank account number: exactly eight ASCII digits.
type AccountNumber = private AccountNumber of text: string

module AccountNumber =
    /// Creates an account number from text of exactly eight ASCII digits.
    let create (text: string) : Result<AccountNumber, string> =
        if text.Length = 8 && isDigits text then
            Ok (AccountNumber text)
        else
            Error (sprintf "an account number has eight ASCII digits, but was %A" text)

    /// The text of the account number.
    let value (AccountNumber text) = text

/// A currency code: exactly three letters A to Z.
type Currency = private Currency of code: string

module Currency =
    /// Creates a currency from text of exactly three letters A to Z.
    let create (text: string) : Result<Currency, string> =
        if text.Length = 3 && Seq.forall isUpper text then
            Ok (Currency text)
        else
            Error (sprintf "a currency code has three letters A to Z, but was %A" text)

    /// The code of the currency.
    let value (Currency code) = code

/// One item of a claim form that passed the check: the parsed amount and
/// the currency it is in.
type CheckedItem = private { Amount: decimal; Currency: Currency }

/// A claim whose form passed the check.
type Claim = private { Account: AccountNumber; Items: CheckedItem list }

/// One item of a converted claim: its worth in euros.
type EuroItem = private { Euros: decimal }

/// A claim whose items were all converted to euros.
type EuroClaim = private { Account: AccountNumber; Items: EuroItem list }

/// Why a claim could not be paid.
type ClaimError =
    | InvalidForm of FormProblem list
    | UnknownCurrencies of Currency list
    | PaymentRefused of reason: string

/// Parses an amount of one to six ASCII digits, optionally followed by a
/// point and exactly two more digits, greater than zero.
let private tryParseAmount (text: string) : decimal option =
    match text.Split '.' with
    | [| whole |] when isDigits whole && whole.Length <= 6 ->
        let amount = decimal (int whole)
        if amount > 0m then Some amount else None
    | [| whole; fraction |]
        when isDigits whole && whole.Length <= 6 && fraction.Length = 2 && isDigits fraction ->
        let amount = decimal (int whole * 100 + int fraction) / 100m
        if amount > 0m then Some amount else None
    | _ -> None

/// Checks one item of a claim form, reporting the amount before the currency.
let private checkItem (number: int) (item: ItemForm) : Result<CheckedItem, FormProblem list> =
    let amountResult =
        match tryParseAmount item.Amount with
        | Some amount -> Ok amount
        | None -> Error (InvalidAmount number)
    let currencyResult =
        Currency.create item.Currency
        |> Result.mapError (fun _ -> InvalidCurrency number)
    match amountResult, currencyResult with
    | Ok amount, Ok currency -> Ok { Amount = amount; Currency = currency }
    | Error amountProblem, Error currencyProblem -> Error [amountProblem; currencyProblem]
    | Error amountProblem, Ok _ -> Error [amountProblem]
    | Ok _, Error currencyProblem -> Error [currencyProblem]

/// Keeps the values of a list of results, collecting every problem in order.
let private collect (results: Result<'value, FormProblem list> list) : Result<'value list, FormProblem list> =
    let folder acc result =
        match acc, result with
        | Ok values, Ok value -> Ok (value :: values)
        | Ok _, Error problems -> Error problems
        | Error _, Ok _ -> acc
        | Error problems, Error more -> Error (problems @ more)
    List.fold folder (Ok []) results
    |> Result.map List.rev

/// Checks a claim form and returns the checked claim, or every problem with
/// the form, in the order of the form: the account first, then item by item,
/// within an item the amount before the currency.
let check (form: ClaimForm) : Result<Claim, FormProblem list> =
    let accountResult =
        AccountNumber.create form.Account
        |> Result.mapError (fun _ -> [InvalidAccount])
    let itemsResult =
        if List.isEmpty form.Items then
            Error [NoItems]
        else
            form.Items
            |> List.mapi (fun index item -> checkItem (index + 1) item)
            |> collect
    match accountResult, itemsResult with
    | Ok account, Ok items -> Ok { Account = account; Items = items }
    | Error accountProblems, Error itemProblems -> Error (accountProblems @ itemProblems)
    | Error accountProblems, Ok _ -> Error accountProblems
    | Ok _, Error itemProblems -> Error itemProblems

/// Converts every item of a checked claim to euros with the given rates,
/// where a rate says how many euros one unit is worth. Returns the
/// currencies of the form without a rate, each once, in the order of the
/// form, if any rate is missing.
let convert (rates: Map<Currency, decimal>) (claim: Claim) : Result<EuroClaim, Currency list> =
    let missing =
        claim.Items
        |> List.map (fun item -> item.Currency)
        |> List.distinct
        |> List.filter (fun currency -> not (Map.containsKey currency rates))
    if List.isEmpty missing then
        Ok {
            Account = claim.Account
            Items = [
                for item in claim.Items do
                    { Euros = item.Amount * Map.find item.Currency rates }
            ]
        }
    else
        Error missing

/// Sums a converted claim in euros, rounding every item to two decimals, a
/// half away from zero, before adding it.
let total (claim: EuroClaim) : decimal =
    claim.Items
    |> List.sumBy (fun item -> System.Math.Round(item.Euros, 2, System.MidpointRounding.AwayFromZero))

/// Pays a claim form: checks the form, loads the rates once for a valid
/// form, converts the amounts, and pays the total once when every amount
/// could be converted. Nothing happens before the returned async is started.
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
            | Error missing ->
                return Error (UnknownCurrencies missing)
            | Ok converted ->
                let amount = total converted
                let! paid = pay claim.Account amount
                let receipt =
                    match paid with
                    | Ok number -> Ok { Number = number; Total = amount }
                    | Error reason -> Error (PaymentRefused reason)
                return receipt
    }
