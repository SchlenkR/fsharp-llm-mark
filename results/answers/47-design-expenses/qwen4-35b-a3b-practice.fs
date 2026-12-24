module Solution

open Given
open System

// ---------- Domain types ----------

type AccountNumber private =
    | AccountNumber of string

module AccountNumber =
    /// An account number is exactly 8 ASCII digits.
    let create (text: string) : Result<AccountNumber, string> =
        if text.Length = 8 && text.ToCharArray() |> Array.forall (fun c -> c >= '0' && c <= '9') then
            Ok (AccountNumber text)
        else
            Error "An account number has exactly 8 ASCII digits."

    let value (AccountNumber text) = text

type Currency private =
    | Currency of string

module Currency =
    /// A currency is exactly 3 letters A to Z.
    let create (text: string) : Result<Currency, string> =
        if text.Length = 3 && text.ToCharArray() |> Array.forall (fun c -> c >= 'A' && c <= 'Z') then
            Ok (Currency text)
        else
            Error "A currency has exactly 3 letters A to Z."

    let value (Currency text) = text

type CheckedItem =
    { Amount: decimal
      Currency: Currency }

/// A claim that passed check.
type CheckedClaim =
    { Account: AccountNumber
      Items: CheckedItem list }

/// A claim whose amounts have been converted to euros.
type ConvertedClaim =
    { Account: AccountNumber
      Amounts: decimal list }

type ClaimError =
    | InvalidForm of FormProblem list
    | UnknownCurrencies of Currency list
    | PaymentRefused of reason: string

// ---------- Step 1: check ----------

let private isDigits (text: string) =
    text.Length > 0
    && text.ToCharArray() |> Array.forall (fun c -> c >= '0' && c <= '9')

/// One to six ASCII digits, optionally followed by a point and exactly two more digits.
let private tryParseAmount (text: string) : decimal option =
    match text.Split('.') with
    | [| whole |] when isDigits whole && whole.Length <= 6 ->
        Some (decimal (int whole))
    | [| whole; fraction |] when isDigits whole && whole.Length <= 6 && fraction.Length = 2 && isDigits fraction ->
        Some (decimal (int whole) + decimal (int fraction) / 100m)
    | _ ->
        None

let check (form: ClaimForm) : Result<CheckedClaim, FormProblem list> =
    let problems = ResizeArray<FormProblem>()

    let account =
        match AccountNumber.create form.Account with
        | Ok account -> Some account
        | Error _ ->
            problems.Add InvalidAccount
            None

    if form.Items.IsEmpty then
        problems.Add NoItems

    let items =
        form.Items
        |> List.mapi (fun index item ->
            let number = index + 1

            let amount =
                match tryParseAmount item.Amount with
                | Some amount when amount > 0m -> Some amount
                | _ ->
                    problems.Add (InvalidAmount number)
                    None

            let currency =
                match Currency.create item.Currency with
                | Ok currency -> Some currency
                | Error _ ->
                    problems.Add (InvalidCurrency number)
                    None

            Option.map2 (fun amount currency -> { Amount = amount; Currency = currency }) amount currency)

    if problems.Count > 0 then
        Error (Seq.toList problems)
    else
        Ok
            { Account = Option.get account
              Items = List.choose id items }

// ---------- Step 2: convert ----------

let convert (rates: Map<Currency, decimal>) (claim: CheckedClaim) : Result<ConvertedClaim, Currency list> =
    let missing = ResizeArray<Currency>()

    let amounts =
        claim.Items
        |> List.map (fun item ->
            match Map.tryFind item.Currency rates with
            | Some rate -> Some (item.Amount * rate)
            | None ->
                missing.Add item.Currency
                None)

    if missing.Count > 0 then
        Error (Seq.toList missing |> List.distinct)
    else
        Ok
            { Account = claim.Account
              Amounts = List.choose id amounts }

// ---------- Step 3: total ----------

let total (claim: ConvertedClaim) : decimal =
    claim.Amounts
    |> List.sumBy (fun amount -> Math.Round(amount, 2, MidpointRounding.AwayFromZero))

// ---------- Submit ----------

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
                let! payment = pay converted.Account (total converted)

                match payment with
                | Ok number ->
                    return Ok { Number = number; Total = total converted }
                | Error reason ->
                    return Error (PaymentRefused reason)
    }
