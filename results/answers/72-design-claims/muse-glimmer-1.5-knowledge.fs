module Solution

open Given

let private isAsciiDigit (c: char) : bool =
    c >= '0' && c <= '9'

let private isValidAccount (s: string) : bool =
    s.Length = 8 && Seq.forall isAsciiDigit s

let private tryParseAmount (s: string) : decimal option =
    if String.IsNullOrEmpty s then
        None
    else
        let parts = s.Split('.')

        let valid =
            match parts with
            | [| intPart |] ->
                intPart.Length >= 1
                && intPart.Length <= 6
                && Seq.forall isAsciiDigit intPart
            | [| intPart; fracPart |] ->
                intPart.Length >= 1
                && intPart.Length <= 6
                && Seq.forall isAsciiDigit intPart
                && fracPart.Length = 2
                && Seq.forall isAsciiDigit fracPart
            | _ -> false

        if not valid then
            None
        else
            let value = Decimal.Parse(s, System.Globalization.CultureInfo.InvariantCulture)

            if value > 0m then
                Some value
            else
                None

type AccountNumber =
    | private AccountNumber of string

module AccountNumber =
    let value (AccountNumber s) : string = s

type Currency =
    | private Currency of string

module Currency =
    let private isValidCode (code: string) : bool =
        code.Length = 3 && Seq.forall (fun c -> c >= 'A' && c <= 'Z') code

    let create (code: string) : Result<Currency, string> =
        if isValidCode code then
            Ok (Currency code)
        else
            Error "Invalid currency"

    let value (Currency s) : string = s

type CheckedClaim =
    | private CheckedClaim of AccountNumber * (decimal * Currency) list

type ConvertedClaim =
    | private ConvertedClaim of AccountNumber * decimal list

type ClaimError =
    | InvalidForm of FormProblem list
    | UnknownCurrencies of Currency list
    | PaymentRefused of reason: string

let check (form: ClaimForm) : Result<CheckedClaim, FormProblem list> =
    let accountProblems =
        if isValidAccount form.Account then
            []
        else
            [ InvalidAccount ]

    let itemResults =
        form.Items
        |> List.mapi (fun zeroBased item ->
            let index = zeroBased + 1
            let amountOpt = tryParseAmount item.Amount

            let currencyOpt =
                match Currency.create item.Currency with
                | Ok currency -> Some currency
                | Error _ -> None

            let problems =
                let amountProblem =
                    if Option.isNone amountOpt then
                        [ InvalidAmount index ]
                    else
                        []

                let currencyProblem =
                    if Option.isNone currencyOpt then
                        [ InvalidCurrency index ]
                    else
                        []

                amountProblem @ currencyProblem

            let checkedItem =
                match amountOpt, currencyOpt with
                | Some amount, Some currency -> Some (amount, currency)
                | _ -> None

            (problems, checkedItem))

    let itemProblems = itemResults |> List.collect fst

    let allProblems =
        if List.isEmpty form.Items then
            accountProblems @ [ NoItems ]
        else
            accountProblems @ itemProblems

    if List.isEmpty allProblems then
        let account = AccountNumber form.Account
        let items = itemResults |> List.choose snd
        Ok (CheckedClaim (account, items))
    else
        Error allProblems

let convert
    (rates: Map<Currency, decimal>)
    (claim: CheckedClaim)
    : Result<ConvertedClaim, Currency list> =
    let CheckedClaim (account, items) = claim

    let missing =
        items
        |> List.map snd
        |> List.filter (fun currency -> Map.tryFind currency rates = None)
        |> List.distinct

    if List.isEmpty missing then
        let euroAmounts =
            items
            |> List.map (fun (amount, currency) -> amount * Map.find currency rates)

        Ok (ConvertedClaim (account, euroAmounts))
    else
        Error missing

let total (claim: ConvertedClaim) : decimal =
    let ConvertedClaim (_, amounts) = claim

    amounts
    |> List.sumBy (fun amount ->
        System.Math.Round(amount, 2, System.MidpointRounding.AwayFromZero))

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
            | Error currencies -> return Error (UnknownCurrencies currencies)
            | Ok converted ->
                let totalAmount = total converted
                let ConvertedClaim (account, _) = converted
                let! payment = pay account totalAmount

                match payment with
                | Ok number -> return Ok { Number = number; Total = totalAmount }
                | Error reason -> return Error (PaymentRefused reason)
    }
