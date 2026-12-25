module Solution

open Given

type AccountNumber = private AccountNumber of string

module AccountNumber =
    let value (AccountNumber text) = text

type Currency = private Currency of string

module Currency =
    let value (Currency text) = text

    let create (text: string) : Result<Currency, string> =
        if isNull text then
            Error "Currency must be exactly three letters A to Z."
        elif text.Length = 3 && text |> Seq.forall (fun c -> c >= 'A' && c <= 'Z') then
            Ok (Currency text)
        else
            Error "Currency must be exactly three letters A to Z."

type CheckedClaim = private {
    CheckedAccount: AccountNumber
    CheckedItems: (decimal * Currency) list
}

type ConvertedClaim = private {
    ConvertedAccount: AccountNumber
    ConvertedItems: decimal list
}

type ClaimError =
    | InvalidForm of FormProblem list
    | UnknownCurrencies of Currency list
    | PaymentRefused of reason: string

let private isAsciiDigit (c: char) =
    c >= '0' && c <= '9'

let private isValidAccount (text: string) =
    not (isNull text) && text.Length = 8 && text |> Seq.forall isAsciiDigit

let private parseDigits (text: string) =
    text |> Seq.fold (fun acc c -> acc * 10m + decimal (int c - int '0')) 0m

let private tryParseAmount (text: string) : decimal option =
    if isNull text then
        None
    else
        let dotIndex = text.IndexOf('.')
        if dotIndex < 0 then
            if text.Length >= 1 && text.Length <= 6 && text |> Seq.forall isAsciiDigit then
                let value = parseDigits text
                if value > 0m then Some value else None
            else
                None
        else
            if dotIndex >= 1 && dotIndex <= 6 && text.Length = dotIndex + 3 then
                let integerPart = text.Substring(0, dotIndex)
                let fractionalPart = text.Substring(dotIndex + 1, 2)
                if (integerPart |> Seq.forall isAsciiDigit) && (fractionalPart |> Seq.forall isAsciiDigit) then
                    let value = parseDigits (integerPart + fractionalPart) / 100m
                    if value > 0m then Some value else None
                else
                    None
            else
                None

let check (form: ClaimForm) : Result<CheckedClaim, FormProblem list> =
    let account =
        if isValidAccount form.Account then
            Some (AccountNumber form.Account)
        else
            None

    let accountProblems =
        match account with
        | Some _ -> []
        | None -> [InvalidAccount]

    let noItemsProblems =
        if List.isEmpty form.Items then [NoItems] else []

    let itemProblems, checkedItems =
        form.Items
        |> List.mapi (fun index item -> index + 1, item)
        |> List.fold (fun (problems, items) (itemNumber, item) ->
            let amount = tryParseAmount item.Amount
            let currency = Currency.create item.Currency

            let problems' =
                problems
                @ (match amount with
                   | None -> [InvalidAmount itemNumber]
                   | Some _ -> [])
                @ (match currency with
                   | Error _ -> [InvalidCurrency itemNumber]
                   | Ok _ -> [])

            let items' =
                match amount, currency with
                | Some amountValue, Ok currencyValue ->
                    (amountValue, currencyValue) :: items
                | _ -> items

            problems', items') ([], [])

    let allProblems = accountProblems @ noItemsProblems @ itemProblems

    if List.isEmpty allProblems then
        match account with
        | Some accountNumber ->
            Ok {
                CheckedAccount = accountNumber
                CheckedItems = List.rev checkedItems
            }
        | None ->
            Error [InvalidAccount]
    else
        Error allProblems

let convert
    (rates: Map<Currency, decimal>)
    (claim: CheckedClaim)
    : Result<ConvertedClaim, Currency list> =
    let missing =
        claim.CheckedItems
        |> List.fold (fun (seen, missing) (_, currency) ->
            if Map.containsKey currency rates || Set.contains currency seen then
                seen, missing
            else
                Set.add currency seen, currency :: missing) (Set.empty, [])
        |> snd
        |> List.rev

    if List.isEmpty missing then
        let convertedItems =
            claim.CheckedItems
            |> List.map (fun (amount, currency) ->
                let rate = Map.find currency rates
                amount * rate)

        Ok {
            ConvertedAccount = claim.CheckedAccount
            ConvertedItems = convertedItems
        }
    else
        Error missing

let total (claim: ConvertedClaim) : decimal =
    claim.ConvertedItems
    |> List.sumBy (fun amount ->
        System.Math.Round(amount, 2, System.MidpointRounding.AwayFromZero))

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
                let! payment = pay claim.CheckedAccount amount

                match payment with
                | Ok number ->
                    return Ok { Number = number; Total = amount }
                | Error reason ->
                    return Error (PaymentRefused reason)
    }
