module Solution

open System
open Given

let private isAsciiDigit (c: char) = c >= '0' && c <= '9'
let private isAsciiUpper (c: char) = c >= 'A' && c <= 'Z'
let private digitValue (c: char) = int c - int '0'

type AccountNumber = private
    | AccountNumber of string

type Currency = private
    | Currency of string

module AccountNumber =
    let create (text: string) : Result<AccountNumber, unit> =
        if not (isNull text) && text.Length = 8 && Seq.forall isAsciiDigit text then
            Ok (AccountNumber text)
        else
            Error ()

    let value (AccountNumber text) : string = text

module Currency =
    let create (text: string) : Result<Currency, unit> =
        if not (isNull text) && text.Length = 3 && Seq.forall isAsciiUpper text then
            Ok (Currency text)
        else
            Error ()

    let value (Currency text) : string = text

type CheckedClaim = private
    | CheckedClaim of AccountNumber * (decimal * Currency) list

type ConvertedClaim = private
    | ConvertedClaim of AccountNumber * decimal list

type ClaimError =
    | InvalidForm of FormProblem list
    | UnknownCurrencies of Currency list
    | PaymentRefused of reason: string

let private tryParseAmount (text: string) : decimal option =
    if isNull text then
        None
    else
        let length = text.Length
        let point = text.IndexOf('.')
        let integerLength = if point < 0 then length else point
        let validShape = integerLength >= 1 && integerLength <= 6 && (point < 0 || length = point + 3)

        if not validShape then
            None
        else
            let integerText = text.Substring(0, integerLength)
            let fractionIsValid =
                if point < 0 then
                    true
                else
                    isAsciiDigit (text.[point + 1]) && isAsciiDigit (text.[point + 2])

            if not (Seq.forall isAsciiDigit integerText) || not fractionIsValid then
                None
            else
                let units =
                    integerText
                    |> Seq.fold (fun value c -> value * 10M + decimal (digitValue c)) 0M

                let amount =
                    if point < 0 then
                        units
                    else
                        let fraction = digitValue (text.[point + 1]) * 10 + digitValue (text.[point + 2])
                        units + (decimal fraction / 100M)

                if amount > 0M then
                    Some amount
                else
                    None

let private validateItem (itemNumber: int) (item: ItemForm) =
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

    let problems = amountProblems @ currencyProblems

    match amount, currency, problems with
    | Some value, Ok code, [] -> Ok (value, code)
    | _ -> Error problems

let private collectItems
    (results: Result<decimal * Currency, FormProblem list> list)
    : Result<(decimal * Currency) list, FormProblem list> =
    let problems =
        results
        |> List.choose (function
            | Error itemProblems -> Some itemProblems
            | Ok _ -> None)
        |> List.concat

    if List.isEmpty problems then
        let items =
            results
            |> List.choose (function
                | Ok item -> Some item
                | Error _ -> None)

        Ok items
    else
        Error problems

let check (form: ClaimForm) : Result<CheckedClaim, FormProblem list> =
    let account =
        match AccountNumber.create form.Account with
        | Ok value -> Ok value
        | Error _ -> Error [ InvalidAccount ]

    let items =
        if List.isEmpty form.Items then
            Error [ NoItems ]
        else
            form.Items
            |> List.mapi (fun index item -> validateItem (index + 1) item)
            |> collectItems

    match account, items with
    | Ok account, Ok items ->
        Ok (CheckedClaim (account, items))
    | Error accountProblems, Error itemProblems ->
        Error (accountProblems @ itemProblems)
    | Error problems, Ok _ ->
        Error problems
    | Ok _, Error problems ->
        Error problems

let private distinctCurrencies (currencies: Currency list) : Currency list =
    let rec loop seen acc remaining =
        match remaining with
        | [] -> List.rev acc
        | currency :: rest ->
            if Set.contains currency seen then
                loop seen acc rest
            else
                loop (Set.add currency seen) (currency :: acc) rest

    loop Set.empty [] currencies

let convert
    (rates: Map<Currency, decimal>)
    (claim: CheckedClaim)
    : Result<ConvertedClaim, Currency list> =
    let (CheckedClaim (account, items)) = claim

    let missing =
        items
        |> List.map (fun (_, currency) -> currency)
        |> List.filter (fun currency -> not (Map.containsKey currency rates))
        |> distinctCurrencies

    if List.isEmpty missing then
        let amounts =
            items
            |> List.map (fun (amount, currency) -> amount * rates.[currency])

        Ok (ConvertedClaim (account, amounts))
    else
        Error missing

let total (claim: ConvertedClaim) : decimal =
    let (ConvertedClaim (_, amounts)) = claim

    amounts
    |> List.fold (fun sum amount ->
        sum + Decimal.Round(amount, 2, MidpointRounding.AwayFromZero)) 0M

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
                let amount = total converted
                let (ConvertedClaim (account, _)) = converted
                let! payment = pay account amount

                match payment with
                | Ok number ->
                    let receipt : Receipt = { Number = number; Total = amount }
                    return Ok receipt
                | Error reason ->
                    return Error (PaymentRefused reason)
    }
