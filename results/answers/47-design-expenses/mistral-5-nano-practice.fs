module Solution

open Given
open System

let private isValidAccount (text: string) : bool =
    not (String.IsNullOrEmpty text)
    && text.Length = 8
    && text |> Seq.forall (fun c -> c >= '0' && c <= '9')

let private isValidCurrency (text: string) : bool =
    not (String.IsNullOrEmpty text)
    && text.Length = 3
    && text |> Seq.forall (fun c -> c >= 'A' && c <= 'Z')

type AccountNumber =
    private
    | AccountNumber of string

module AccountNumber =
    let value (account: AccountNumber) : string =
        match account with
        | AccountNumber text -> text

    let create (text: string) : Result<AccountNumber, string> =
        if isValidAccount text then
            Ok (AccountNumber text)
        else
            Error "An account number must contain exactly 8 ASCII digits."

type Currency =
    private
    | Currency of string

module Currency =
    let value (currency: Currency) : string =
        match currency with
        | Currency text -> text

    let create (text: string) : Result<Currency, string> =
        if isValidCurrency text then
            Ok (Currency text)
        else
            Error "A currency must contain exactly 3 letters A to Z."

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

let private tryParseAmount (text: string) : decimal option =
    if String.IsNullOrEmpty text then
        None
    else
        let dot = text.IndexOf('.')
        let wholeLength, fractionLength =
            if dot < 0 then text.Length, 0
            elif dot = text.LastIndexOf('.') then dot, text.Length - dot - 1
            else -1, -1

        if wholeLength < 1 || wholeLength > 6 then
            None
        elif dot >= 0 && fractionLength <> 2 then
            None
        else
            let whole = text.Substring(0, wholeLength)
            let fraction =
                if dot < 0 then ""
                else text.Substring(dot + 1)

            let digitsValid value =
                value |> Seq.forall (fun c -> c >= '0' && c <= '9')

            if not (digitsValid whole) || not (digitsValid fraction) then
                None
            else
                let mutable wholeValue = 0
                for c in whole do
                    wholeValue <- wholeValue * 10 + (int c - int '0')

                let mutable fractionValue = 0
                for c in fraction do
                    fractionValue <- fractionValue * 10 + (int c - int '0')

                let amount = decimal wholeValue + decimal fractionValue / 100m
                if amount > 0m then Some amount else None

let check (form: ClaimForm) : Result<CheckedClaim, FormProblem list> =
    let accountProblems =
        if isValidAccount form.Account then []
        else [ InvalidAccount ]

    let itemProblemsAndValues =
        form.Items
        |> List.mapi (fun index item ->
            let itemNumber = index + 1
            let amount = tryParseAmount item.Amount
            let currency =
                match Currency.create item.Currency with
                | Ok value -> Some value
                | Error _ -> None

            let problems =
                [ if amount.IsNone then yield InvalidAmount itemNumber
                  if currency.IsNone then yield InvalidCurrency itemNumber ]

            problems, (match amount, currency with
                       | Some amount, Some currency -> Some (amount, currency)
                       | _ -> None))

    let itemProblems = itemProblemsAndValues |> List.collect fst
    let noItemProblems = if List.isEmpty form.Items then [ NoItems ] else []
    let problems = accountProblems @ noItemProblems @ itemProblems

    if not problems.IsEmpty then
        Error problems
    else
        let items =
            itemProblemsAndValues
            |> List.map (fun (_, value) ->
                match value with
                | Some item -> item
                | None -> failwith "A valid claim cannot contain an invalid item.")

        match AccountNumber.create form.Account with
        | Ok account -> Ok (CheckedClaim (account, items))
        | Error _ -> Error [ InvalidAccount ]

let private missingCurrencies (rates: Map<Currency, decimal>) (items: (decimal * Currency) list) : Currency list =
    items
    |> List.fold (fun (missing, seen) (_, currency) ->
        if List.contains currency seen then
            missing, seen
        else
            let seen = currency :: seen
            if Map.containsKey currency rates then
                missing, seen
            else
                currency :: missing, seen)
        ([], [])
    |> fst
    |> List.rev

let convert (rates: Map<Currency, decimal>) (claim: CheckedClaim) : Result<ConvertedClaim, Currency list> =
    match claim with
    | CheckedClaim (account, items) ->
        let missing = missingCurrencies rates items
        if not missing.IsEmpty then
            Error missing
        else
            let convertedItems =
                items
                |> List.map (fun (amount, currency) -> amount * Map.find currency rates)

            Ok (ConvertedClaim (account, convertedItems))

let total (claim: ConvertedClaim) : decimal =
    match claim with
    | ConvertedClaim (_, items) ->
        items
        |> List.sumBy (fun amount -> Decimal.Round(amount, 2, MidpointRounding.AwayFromZero))

let submit
    (loadRates: Async<Map<Currency, decimal>>)
    (pay: AccountNumber -> decimal -> Async<Result<string, string>>)
    (form: ClaimForm)
    : Async<Result<Receipt, ClaimError>> =
    async {
        match check form with
        | Error problems -> return Error (InvalidForm problems)
        | Ok (CheckedClaim (account, _) as claim) ->
            let! rates = loadRates
            match convert rates claim with
            | Error currencies -> return Error (UnknownCurrencies currencies)
            | Ok converted ->
                let amount = total converted
                let! payment = pay account amount
                match payment with
                | Ok number -> return Ok { Number = number; Total = amount }
                | Error reason -> return Error (PaymentRefused reason)
    }
