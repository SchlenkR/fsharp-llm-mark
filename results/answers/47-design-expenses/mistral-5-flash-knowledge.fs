module Solution

open System
open Given

let private isAsciiDigit c = c >= '0' && c <= '9'
let private isAsciiUpperLetter c = c >= 'A' && c <= 'Z'

let private isValidAccountNumber (text: string) =
    not (isNull text)
    && text.Length = 8
    && Seq.forall isAsciiDigit text

let private isValidCurrency (text: string) =
    not (isNull text)
    && text.Length = 3
    && Seq.forall isAsciiUpperLetter text

let private tryParseAmount (text: string) =
    if isNull text then
        None
    else
        let point = text.IndexOf('.')
        let wholeLength = if point < 0 then text.Length else point

        if wholeLength < 1 || wholeLength > 6 then
            None
        elif point >= 0 && point + 3 <> text.Length then
            None
        else
            let mutable valid = true
            let mutable whole = 0M

            for i = 0 to wholeLength - 1 do
                let c = text.[i]

                if isAsciiDigit c then
                    whole <- whole * 10M + decimal (int c - int '0')
                else
                    valid <- false

            let mutable fraction = 0M

            if point >= 0 then
                for i = point + 1 to text.Length - 1 do
                    let c = text.[i]

                    if isAsciiDigit c then
                        fraction <- fraction * 10M + decimal (int c - int '0')
                    else
                        valid <- false

            let amount =
                if point < 0 then
                    whole
                else
                    whole + fraction / 100M

            if valid && amount > 0M then
                Some amount
            else
                None

type AccountNumber = private AccountNumber of string

module AccountNumber =
    let create (text: string) : Result<AccountNumber, string> =
        if isValidAccountNumber text then
            Ok (AccountNumber text)
        else
            Error "An account number must contain exactly 8 ASCII digits."

    let value (AccountNumber text) = text

type Currency = private Currency of string

module Currency =
    let create (text: string) : Result<Currency, string> =
        if isValidCurrency text then
            Ok (Currency text)
        else
            Error "A currency must contain exactly 3 letters A to Z."

    let value (Currency text) = text

type CheckedItem = private CheckedItem of decimal * Currency
type CheckedClaim = private CheckedClaim of AccountNumber * CheckedItem list
type ConvertedClaim = private ConvertedClaim of AccountNumber * decimal list

type ClaimError =
    | InvalidForm of FormProblem list
    | UnknownCurrencies of Currency list
    | PaymentRefused of reason: string

let check (form: ClaimForm) : Result<CheckedClaim, FormProblem list> =
    let account, accountProblems =
        match AccountNumber.create form.Account with
        | Ok account -> Some account, []
        | Error _ -> None, [ InvalidAccount ]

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

            let checkedItem =
                match amount, currency with
                | Some amount, Ok currency ->
                    Some (CheckedItem(amount, currency))
                | _ ->
                    None

            amountProblems @ currencyProblems, checkedItem)

    let noItemsProblems =
        if List.isEmpty form.Items then
            [ NoItems ]
        else
            []

    let problems =
        accountProblems
        @ noItemsProblems
        @ (validatedItems |> List.collect fst)

    if not (List.isEmpty problems) then
        Error problems
    else
        match account with
        | Some account ->
            let items = validatedItems |> List.choose snd
            Ok (CheckedClaim(account, items))
        | None ->
            Error [ InvalidAccount ]

let convert
    (rates: Map<Currency, decimal>)
    (claim: CheckedClaim)
    : Result<ConvertedClaim, Currency list> =
    let (CheckedClaim(account, items)) = claim

    let rec loop remaining seenMissing missingReversed amountsReversed =
        match remaining with
        | [] ->
            if List.isEmpty missingReversed then
                Ok (ConvertedClaim(account, List.rev amountsReversed))
            else
                Error (List.rev missingReversed)

        | CheckedItem(amount, currency) :: rest ->
            match Map.tryFind currency rates with
            | Some rate ->
                loop
                    rest
                    seenMissing
                    missingReversed
                    ((amount * rate) :: amountsReversed)

            | None when Set.contains currency seenMissing ->
                loop rest seenMissing missingReversed amountsReversed

            | None ->
                loop
                    rest
                    (Set.add currency seenMissing)
                    (currency :: missingReversed)
                    amountsReversed

    loop items Set.empty [] []

let total (claim: ConvertedClaim) : decimal =
    let (ConvertedClaim(_, amounts)) = claim

    amounts
    |> List.fold
        (fun sum amount ->
            sum + Decimal.Round(amount, 2, MidpointRounding.AwayFromZero))
        0M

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
