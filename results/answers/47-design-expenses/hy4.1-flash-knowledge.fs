module Solution

open System
open Given

let private isAsciiDigit (c: char) =
    c >= '0' && c <= '9'

let private isAsciiUpperLetter (c: char) =
    c >= 'A' && c <= 'Z'

let private isValidAccountText (text: string) =
    not (isNull text) && text.Length = 8 && (text |> Seq.forall isAsciiDigit)

let private isValidCurrencyText (text: string) =
    not (isNull text) && text.Length = 3 && (text |> Seq.forall isAsciiUpperLetter)

let private parseAmount (text: string) : decimal option =
    if isNull text || text.Length = 0 || text.Length > 9 then
        None
    else
        let dot = text.IndexOf('.')
        if dot < 0 then
            if text.Length <= 6 && (text |> Seq.forall isAsciiDigit) then
                let mutable units = 0L
                for ch in text do
                    units <- units * 10L + int64 (int ch - int '0')
                if units = 0L then
                    None
                else
                    Some (decimal units)
            else
                None
        else
            if dot >= 1 && dot <= 6 && text.Length = dot + 3
               && (text.Substring(0, dot) |> Seq.forall isAsciiDigit)
               && (text.Substring(dot + 1, 2) |> Seq.forall isAsciiDigit) then
                let mutable units = 0L
                for i = 0 to dot - 1 do
                    units <- units * 10L + int64 (int (text.[i]) - int '0')
                let cents =
                    int64 ((int (text.[dot + 1]) - int '0') * 10 + (int (text.[dot + 2]) - int '0'))
                if units = 0L && cents = 0L then
                    None
                else
                    Some (decimal units + decimal cents / 100m)
            else
                None

type AccountNumber = private AccountNumberValue of string

[<CompilationRepresentation(CompilationRepresentationFlags.ModuleSuffix)>]
module AccountNumber =
    let create (text: string) : Result<AccountNumber, string> =
        if isValidAccountText text then
            Ok (AccountNumberValue text)
        else
            Error "Account number must be exactly 8 ASCII digits."

    let value (AccountNumberValue text) = text

type Currency = private CurrencyValue of string

[<CompilationRepresentation(CompilationRepresentationFlags.ModuleSuffix)>]
module Currency =
    let create (text: string) : Result<Currency, string> =
        if isValidCurrencyText text then
            Ok (CurrencyValue text)
        else
            Error "Currency must be exactly 3 ASCII letters A to Z."

    let value (CurrencyValue text) = text

type CheckedItem = private { CheckedAmount: decimal; CheckedCurrency: Currency }

type CheckedClaim = private CheckedClaimValue of AccountNumber * CheckedItem list

type ConvertedItem = private { EuroAmount: decimal }

type ConvertedClaim = private ConvertedClaimValue of AccountNumber * ConvertedItem list

type ClaimError =
    | InvalidForm of FormProblem list
    | UnknownCurrencies of Currency list
    | PaymentRefused of reason: string

let check (form: ClaimForm) : Result<CheckedClaim, FormProblem list> =
    let accountResult = AccountNumber.create form.Account

    let initialProblemsRev =
        match accountResult with
        | Ok _ -> []
        | Error _ -> [ InvalidAccount ]

    let initialProblemsRev =
        if List.isEmpty form.Items then
            NoItems :: initialProblemsRev
        else
            initialProblemsRev

    let rec loop index items problemsRev checkedRev =
        match items with
        | [] -> problemsRev, checkedRev
        | item :: rest ->
            let amountResult = parseAmount item.Amount
            let currencyResult = Currency.create item.Currency

            let problemsRev =
                match amountResult with
                | None -> InvalidAmount index :: problemsRev
                | Some _ -> problemsRev

            let problemsRev =
                match currencyResult with
                | Error _ -> InvalidCurrency index :: problemsRev
                | Ok _ -> problemsRev

            let checkedRev =
                match amountResult, currencyResult with
                | Some amount, Ok currency ->
                    let checkedItem : CheckedItem =
                        { CheckedAmount = amount; CheckedCurrency = currency }
                    checkedItem :: checkedRev
                | _ -> checkedRev

            loop (index + 1) rest problemsRev checkedRev

    let problemsRev, checkedRev = loop 1 form.Items initialProblemsRev []

    match List.rev problemsRev with
    | [] ->
        match accountResult with
        | Ok account -> Ok (CheckedClaimValue (account, List.rev checkedRev))
        | Error _ -> Error [ InvalidAccount ]
    | problems -> Error problems

let convert (rates: Map<Currency, decimal>) (claim: CheckedClaim) : Result<ConvertedClaim, Currency list> =
    let (CheckedClaimValue (account, items)) = claim

    let rec collectUnknown (seen: Set<Currency>) (unknownRev: Currency list) remaining =
        match remaining with
        | [] -> List.rev unknownRev
        | item :: rest ->
            let currency = item.CheckedCurrency
            if Map.containsKey currency rates || Set.contains currency seen then
                collectUnknown seen unknownRev rest
            else
                collectUnknown (Set.add currency seen) (currency :: unknownRev) rest

    match collectUnknown Set.empty<Currency> [] items with
    | [] ->
        let convertedItems =
            items
            |> List.map (fun item ->
                let rate = Map.find item.CheckedCurrency rates
                let convertedItem : ConvertedItem = { EuroAmount = item.CheckedAmount * rate }
                convertedItem)
        Ok (ConvertedClaimValue (account, convertedItems))
    | unknown -> Error unknown

let total (claim: ConvertedClaim) : decimal =
    let (ConvertedClaimValue (_, items)) = claim
    items
    |> List.sumBy (fun item -> Math.Round(item.EuroAmount, 2, MidpointRounding.AwayFromZero))

let submit
    (loadRates: Async<Map<Currency, decimal>>)
    (pay: AccountNumber -> decimal -> Async<Result<string, string>>)
    (form: ClaimForm) : Async<Result<Receipt, ClaimError>> =
    async {
        match check form with
        | Error problems ->
            return Error (InvalidForm problems)
        | Ok checked ->
            let! rates = loadRates
            match convert rates checked with
            | Error unknown ->
                return Error (UnknownCurrencies unknown)
            | Ok converted ->
                let (ConvertedClaimValue (account, _)) = converted
                let amount = total converted
                let! payment = pay account amount
                match payment with
                | Ok number ->
                    return Ok { Number = number; Total = amount }
                | Error reason ->
                    return Error (PaymentRefused reason)
    }
