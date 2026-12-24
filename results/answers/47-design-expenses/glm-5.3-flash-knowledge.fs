module Solution

open System
open Given

// ---------- AccountNumber ----------

[<Struct>]
type AccountNumber =
    private AccountNumber of value: string

module AccountNumber =
    let create (text: string) : Result<AccountNumber, unit> =
        if String.length text = 8
           && Seq.forall (fun c -> c >= '0' && c <= '9') text then
            Ok (AccountNumber text)
        else
            Error ()

    let value (AccountNumber value) = value

// ---------- Currency ----------

[<Struct>]
type Currency =
    private Currency of value: string

module Currency =
    type CreateError =
        | NotThreeLetters

    let create (text: string) : Result<Currency, CreateError> =
        if String.length text = 3
           && Seq.forall (fun c -> c >= 'A' && c <= 'Z') text then
            Ok (Currency text)
        else
            Error NotThreeLetters

    let value (Currency value) = value

// ---------- Claims ----------

type CheckedItem =
    private { Amount: decimal
              Currency: Currency }

type CheckedClaim =
    private { Account: AccountNumber
              Items: CheckedItem list }

type ConvertedItem =
    private { Euros: decimal }

type ConvertedClaim =
    private { Account: AccountNumber
              Items: ConvertedItem list }

// ---------- Amount parsing ----------

let private isDigit (c: char) = c >= '0' && c <= '9'

let private parseAmount (text: string) : Result<decimal, unit> =
    let whole, frac =
        match text.Split('.') with
        | [| w |] -> (w, None)
        | [| w; f |] -> (w, Some f)
        | _ -> ("", None)
    let validPart (s: string) =
        String.length s > 0 && Seq.forall isDigit s
    let validFrac =
        match frac with
        | None -> true
        | Some f -> String.length f = 2 && validPart f
    if validPart whole && validFrac then
        let digits =
            whole + (match frac with Some f -> f | None -> "")
        if String.length digits <= 8 then
            let amount = decimal text
            if amount > 0m then Ok amount else Error ()
        else Error ()
    else Error ()

// ---------- check ----------

let check (form: ClaimForm) : Result<CheckedClaim, FormProblem list> =
    let accountProblem =
        match AccountNumber.create form.Account with
        | Ok _ -> []
        | Error () -> [ InvalidAccount ]

    let itemProblems =
        form.Items
        |> List.mapi (fun index item ->
            let number = index + 1
            [
                match parseAmount item.Amount with
                | Ok _ -> ()
                | Error () -> yield InvalidAmount number
                match Currency.create item.Currency with
                | Ok _ -> ()
                | Error _ -> yield InvalidCurrency number
            ])
        |> List.collect id

    let problems = accountProblem @ itemProblems

    if List.isEmpty problems then
        let items =
            form.Items
            |> List.map (fun item ->
                let amount =
                    match parseAmount item.Amount with
                    | Ok a -> a
                    | Error () -> invalidArg "form" "amount"
                let currency =
                    match Currency.create item.Currency with
                    | Ok c -> c
                    | Error _ -> invalidArg "form" "currency"
                { Amount = amount; Currency = currency })
        if List.isEmpty items then
            Error [ NoItems ]
        else
            Ok { Account =
                    match AccountNumber.create form.Account with
                    | Ok a -> a
                    | Error () -> invalidArg "form" "account"
                 Items = items }
    else
        Error problems

// ---------- convert ----------

let convert
    (rates: Map<Currency, decimal>)
    (claim: CheckedClaim)
    : Result<ConvertedClaim, Currency list> =
    let missing =
        claim.Items
        |> List.map (fun item -> item.Currency)
        |> List.distinct
        |> List.filter (fun currency -> not (Map.containsKey currency rates))
    if List.isEmpty missing then
        Ok { Account = claim.Account
             Items =
                claim.Items
                |> List.map (fun item ->
                    let rate = rates.[item.Currency]
                    { Euros = item.Amount * rate }) }
    else
        Error missing

// ---------- total ----------

let total (claim: ConvertedClaim) : decimal =
    claim.Items
    |> List.sumBy (fun item ->
        Math.Round(item.Euros, 2, MidpointRounding.AwayFromZero))

// ---------- submit ----------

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
        | Error problems ->
            return Error (InvalidForm problems)
        | Ok claim ->
            let! rates = loadRates
            match convert rates claim with
            | Error missing ->
                return Error (UnknownCurrencies missing)
            | Ok converted ->
                let amount = total converted
                let! result = pay converted.Account amount
                match result with
                | Ok number ->
                    return Ok { Number = number; Total = amount }
                | Error reason ->
                    return Error (PaymentRefused reason)
    }
