module Solution

open System
open Given

type AccountNumber = private AccountNumber of string

module AccountNumber =
    let value (AccountNumber text) = text

let private tryCreateAccountNumber (text: string) : AccountNumber option =
    let isAsciiDigit c = c >= '0' && c <= '9'

    if not (isNull text) && text.Length = 8 && text |> Seq.forall isAsciiDigit then
        Some (AccountNumber text)
    else
        None

type Currency = private Currency of string

module Currency =
    let value (Currency text) = text

    let create (text: string) : Result<Currency, string> =
        let isAsciiUpper c = c >= 'A' && c <= 'Z'

        if not (isNull text) && text.Length = 3 && text |> Seq.forall isAsciiUpper then
            Ok (Currency text)
        else
            Error "Currency must be exactly 3 letters A to Z."

type CheckedItem = private { Amount: decimal; Currency: Currency }
type CheckedClaim = private { Account: AccountNumber; Items: CheckedItem list }
type ConvertedClaim = private { Account: AccountNumber; Items: decimal list }

type ClaimError =
    | InvalidForm of FormProblem list
    | UnknownCurrencies of Currency list
    | PaymentRefused of reason: string

let private tryParseAmount (text: string) : decimal option =
    if isNull text then
        None
    else
        let isAsciiDigit c = c >= '0' && c <= '9'
        let dot = text.IndexOf('.')

        let wholeText, fractionText =
            if dot < 0 then
                text, None
            else
                text.Substring(0, dot), Some(text.Substring(dot + 1))

        let wholeOk =
            wholeText.Length >= 1
            && wholeText.Length <= 6
            && wholeText |> Seq.forall isAsciiDigit

        let fractionOk =
            match fractionText with
            | None -> true
            | Some fraction -> fraction.Length = 2 && fraction |> Seq.forall isAsciiDigit

        if not (wholeOk && fractionOk) then
            None
        else
            let whole =
                wholeText
                |> Seq.fold (fun acc c -> acc * 10m + decimal (int c - int '0')) 0m

            let fraction =
                match fractionText with
                | None -> 0m
                | Some fraction ->
                    let first = int fraction.[0] - int '0'
                    let second = int fraction.[1] - int '0'
                    decimal (first * 10 + second) / 100m

            let value = whole + fraction

            if value > 0m then Some value else None

let check (form: ClaimForm) : Result<CheckedClaim, FormProblem list> =
    let accountResult = tryCreateAccountNumber form.Account

    let accountProblems =
        match accountResult with
        | Some _ -> []
        | None -> [ InvalidAccount ]

    let itemProblems =
        form.Items
        |> List.mapi (fun index item ->
            let itemNumber = index + 1

            [
                match tryParseAmount item.Amount with
                | Some _ -> ()
                | None -> yield InvalidAmount itemNumber

                match Currency.create item.Currency with
                | Ok _ -> ()
                | Error _ -> yield InvalidCurrency itemNumber
            ])
        |> List.concat

    let noItemsProblems =
        if List.isEmpty form.Items then [ NoItems ] else []

    let problems = accountProblems @ noItemsProblems @ itemProblems

    if List.isEmpty problems then
        let account =
            match accountResult with
            | Some account -> account
            | None -> failwith "unreachable"

        let items =
            form.Items
            |> List.map (fun item ->
                let amount =
                    match tryParseAmount item.Amount with
                    | Some amount -> amount
                    | None -> failwith "unreachable"

                let currency =
                    match Currency.create item.Currency with
                    | Ok currency -> currency
                    | Error _ -> failwith "unreachable"

                { Amount = amount; Currency = currency })

        Ok { Account = account; Items = items }
    else
        Error problems

let convert
    (rates: Map<Currency, decimal>)
    (claim: CheckedClaim)
    : Result<ConvertedClaim, Currency list> =
    let missing =
        claim.Items
        |> List.fold
            (fun (seen, missing) item ->
                if Map.containsKey item.Currency rates || Set.contains item.Currency seen then
                    seen, missing
                else
                    Set.add item.Currency seen, item.Currency :: missing)
            (Set.empty, [])
        |> snd
        |> List.rev

    if not (List.isEmpty missing) then
        Error missing
    else
        let amounts =
            claim.Items
            |> List.map (fun item -> item.Amount * Map.find item.Currency rates)

        Ok { Account = claim.Account; Items = amounts }

let total (converted: ConvertedClaim) : decimal =
    converted.Items
    |> List.sumBy (fun amount -> Decimal.Round(amount, 2, MidpointRounding.AwayFromZero))

let submit
    (loadRates: Async<Map<Currency, decimal>>)
    (pay: AccountNumber -> decimal -> Async<Result<string, string>>)
    (form: ClaimForm)
    : Async<Result<Receipt, ClaimError>> =
    async {
        match check form with
        | Error problems -> return Error (InvalidForm problems)
        | Ok claim ->
            let! rates = loadRates

            match convert rates claim with
            | Error missing -> return Error (UnknownCurrencies missing)
            | Ok converted ->
                let amount = total converted
                let! payment = pay claim.Account amount

                match payment with
                | Ok number -> return Ok { Number = number; Total = amount }
                | Error reason -> return Error (PaymentRefused reason)
    }
