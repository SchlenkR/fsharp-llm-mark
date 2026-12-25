module Solution

open Given
open System
open System.Globalization

type AccountNumber = private AccountNumberValue of string

module AccountNumber =
    let private isValid (text: string) =
        if String.IsNullOrEmpty text then
            false
        else
            text.Length = 8 && (text |> Seq.forall (fun c -> c >= '0' && c <= '9'))

    let create (text: string) : Result<AccountNumber, string> =
        if isValid text then
            Ok (AccountNumberValue text)
        else
            Error "Account numbers must contain exactly 8 ASCII digits."

    let value (account: AccountNumber) : string =
        match account with
        | AccountNumberValue text -> text

type Currency = private CurrencyValue of string

module Currency =
    let private isValid (text: string) =
        if String.IsNullOrEmpty text then
            false
        else
            text.Length = 3 && (text |> Seq.forall (fun c -> c >= 'A' && c <= 'Z'))

    let create (text: string) : Result<Currency, string> =
        if isValid text then
            Ok (CurrencyValue text)
        else
            Error "Currencies must contain exactly 3 letters A to Z."

    let value (currency: Currency) : string =
        match currency with
        | CurrencyValue text -> text

type CheckedClaim = private CheckedClaimValue of (AccountNumber * (decimal * Currency) list)
type ConvertedClaim = private ConvertedClaimValue of (AccountNumber * (decimal * Currency) list)

type ClaimError =
    | InvalidForm of FormProblem list
    | UnknownCurrencies of Currency list
    | PaymentRefused of reason: string

let private parseAmount (text: string) : decimal option =
    let isDigit (c: char) = c >= '0' && c <= '9'
    let allDigits (digits: string) = digits |> Seq.forall isDigit

    if String.IsNullOrEmpty text then
        None
    else
        let dot = text.IndexOf('.')
        let valid =
            if dot < 0 then
                text.Length <= 6 && allDigits text
            else if dot < 1 || dot > 6 || text.Length <> dot + 3 then
                false
            else
                allDigits (text.Substring(0, dot)) && allDigits (text.Substring(dot + 1))

        if not valid then
            None
        else
            let amount = Decimal.Parse(text, NumberStyles.Number, CultureInfo.InvariantCulture)
            if amount > 0m then Some amount else None

let check (form: ClaimForm) : Result<CheckedClaim, FormProblem list> =
    let accountResult = AccountNumber.create form.Account
    let initialProblems =
        match accountResult with
        | Ok _ -> []
        | Error _ -> [InvalidAccount]

    let rec loop (index: int) (remaining: ItemForm list) (problems: FormProblem list) (items: (decimal * Currency) list) =
        match remaining with
        | [] -> problems, items
        | item :: rest ->
            let amount = parseAmount item.Amount
            let currency = Currency.create item.Currency

            let problems =
                match amount with
                | Some _ -> problems
                | None -> InvalidAmount index :: problems

            let problems =
                match currency with
                | Ok _ -> problems
                | Error _ -> InvalidCurrency index :: problems

            let items =
                match amount, currency with
                | Some parsedAmount, Ok currency -> (parsedAmount, currency) :: items
                | _ -> items

            loop (index + 1) rest problems items

    let problemsRev, itemsRev = loop 1 form.Items initialProblems []
    let problemsRev =
        if List.isEmpty (form.Items) then NoItems :: problemsRev else problemsRev
    let problems = List.rev problemsRev

    match accountResult with
    | Error _ -> Error problems
    | Ok account ->
        if List.isEmpty problems then
            Ok (CheckedClaimValue (account, List.rev itemsRev))
        else
            Error problems

let private missingCurrencies (rates: Map<Currency, decimal>) (items: (decimal * Currency) list) : Currency list =
    let rec loop (seen: Currency list) (missing: Currency list) (remaining: (decimal * Currency) list) =
        match remaining with
        | [] -> List.rev missing
        | (_, currency) :: rest ->
            if List.contains currency seen then
                loop seen missing rest
            else
                let seen = currency :: seen
                if Map.containsKey currency rates then
                    loop seen missing rest
                else
                    loop seen (currency :: missing) rest

    loop [] [] items

let convert (rates: Map<Currency, decimal>) (claim: CheckedClaim) : Result<ConvertedClaim, Currency list> =
    match claim with
    | CheckedClaimValue (account, items) ->
        let missing = missingCurrencies rates items
        if not (List.isEmpty missing) then
            Error missing
        else
            let convertedItems =
                items
                |> List.map (fun (amount, currency) ->
                    let rate = Map.find currency rates
                    amount * rate, currency)
            Ok (ConvertedClaimValue (account, convertedItems))

let total (claim: ConvertedClaim) : decimal =
    match claim with
    | ConvertedClaimValue (_, items) ->
        items
        |> List.fold (fun sum (amount, _) ->
            sum + Decimal.Round(amount, 2, MidpointRounding.AwayFromZero)) 0m

let submit
    (loadRates: Async<Map<Currency, decimal>>)
    (pay: AccountNumber -> decimal -> Async<Result<string, string>>)
    (form: ClaimForm)
    : Async<Result<Receipt, ClaimError>> =
    async {
        match check form with
        | Error problems ->
            return Error (InvalidForm problems)
        | Ok checkedClaim ->
            let! rates = loadRates
            match convert rates checkedClaim with
            | Error currencies ->
                return Error (UnknownCurrencies currencies)
            | Ok converted ->
                let account =
                    match converted with
                    | ConvertedClaimValue (account, _) -> account
                let amount = total converted
                let! payment = pay account amount
                match payment with
                | Ok number ->
                    let receipt : Receipt = { Number = number; Total = amount }
                    return Ok receipt
                | Error reason ->
                    return Error (PaymentRefused reason)
    }
