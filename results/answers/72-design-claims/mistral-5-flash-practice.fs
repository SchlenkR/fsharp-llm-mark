module Solution

open System
open System.Globalization
open Given

let private isAsciiDigit (c: char) =
    c >= '0' && c <= '9'

let private containsOnlyDigits (text: string) =
    text |> Seq.forall isAsciiDigit

let private isValidAccountText (text: string) =
    if String.IsNullOrEmpty(text) then
        false
    elif text.Length <> 8 then
        false
    else
        containsOnlyDigits text

let private isValidCurrencyText (text: string) =
    if String.IsNullOrEmpty(text) then
        false
    elif text.Length <> 3 then
        false
    else
        text
        |> Seq.forall (fun c -> c >= 'A' && c <= 'Z')

let private tryParseAmount (text: string) : decimal option =
    if String.IsNullOrEmpty(text) then
        None
    else
        let point = text.IndexOf('.')
        let validSyntax =
            if point < 0 then
                text.Length >= 1
                && text.Length <= 6
                && containsOnlyDigits text
            else
                let integerLength = point
                let fraction = text.Substring(point + 1)
                integerLength >= 1
                && integerLength <= 6
                && fraction.Length = 2
                && containsOnlyDigits (text.Substring(0, point))
                && containsOnlyDigits fraction

        if not validSyntax then
            None
        else
            let amount =
                Decimal.Parse(
                    text,
                    NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture
                )

            if amount > 0m then Some amount else None

type AccountNumber =
    private
    | AccountNumber of string

module AccountNumber =
    let value (account: AccountNumber) : string =
        match account with
        | AccountNumber text -> text

let private tryCreateAccountNumber (text: string) : AccountNumber option =
    if isValidAccountText text then
        Some (AccountNumber text)
    else
        None

type Currency =
    private
    | Currency of string

module Currency =
    let value (currency: Currency) : string =
        match currency with
        | Currency text -> text

    let create (text: string) : Result<Currency, string> =
        if isValidCurrencyText text then
            Ok (Currency text)
        else
            Error "A currency must contain exactly three uppercase ASCII letters."

type CheckedClaim =
    private
    | CheckedClaim of AccountNumber * (decimal * Currency) list

type ConvertedClaim =
    private
    | ConvertedClaim of AccountNumber * decimal list

type ClaimError =
    | InvalidForm of FormProblem list
    | UnknownCurrencies of Currency list
    | PaymentRefused of reason: string

let check (form: ClaimForm) : Result<CheckedClaim, FormProblem list> =
    let account = tryCreateAccountNumber form.Account
    let accountProblems =
        match account with
        | Some _ -> []
        | None -> [ InvalidAccount ]

    let validatedItems =
        form.Items
        |> List.mapi (fun index item ->
            let itemNumber = index + 1
            let amount = tryParseAmount item.Amount
            let currency = Currency.create item.Currency

            let amountProblems =
                match amount with
                | Some _ -> []
                | None -> [ InvalidAmount itemNumber ]

            let currencyProblems =
                match currency with
                | Ok _ -> []
                | Error _ -> [ InvalidCurrency itemNumber ]

            let parsedItem =
                match amount, currency with
                | Some value, Ok code -> Some (value, code)
                | _ -> None

            amountProblems @ currencyProblems, parsedItem)

    let noItemsProblem =
        if List.isEmpty form.Items then [ NoItems ] else []

    let problems =
        accountProblems
        @ noItemsProblem
        @ (validatedItems |> List.collect fst)

    if not (List.isEmpty problems) then
        Error problems
    else
        match account with
        | None -> Error problems
        | Some accountNumber ->
            let items =
                validatedItems
                |> List.map (fun (_, parsedItem) -> Option.get parsedItem)

            Ok (CheckedClaim(accountNumber, items))

let convert
    (rates: Map<Currency, decimal>)
    (claim: CheckedClaim)
    : Result<ConvertedClaim, Currency list> =
    let (CheckedClaim(account, items)) = claim

    let missingReversed, _ =
        items
        |> List.fold (fun (missingReversed, seenMissing) (_, currency) ->
            if Map.containsKey currency rates || Set.contains currency seenMissing then
                missingReversed, seenMissing
            else
                currency :: missingReversed, Set.add currency seenMissing)
            ([], Set.empty)

    if not (List.isEmpty missingReversed) then
        Error (List.rev missingReversed)
    else
        let amounts =
            items
            |> List.map (fun (amount, currency) ->
                amount * Map.find currency rates)

        Ok (ConvertedClaim(account, amounts))

let total (claim: ConvertedClaim) : decimal =
    let (ConvertedClaim(_, amounts)) = claim

    amounts
    |> List.fold (fun sum amount ->
        let rounded = Decimal.Round(amount, 2, MidpointRounding.AwayFromZero)
        sum + rounded) 0m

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
                let (ConvertedClaim(account, _)) = converted
                let amount = total converted
                let! payment = pay account amount

                match payment with
                | Ok number ->
                    return Ok { Number = number; Total = amount }
                | Error reason ->
                    return Error (PaymentRefused reason)
    }
