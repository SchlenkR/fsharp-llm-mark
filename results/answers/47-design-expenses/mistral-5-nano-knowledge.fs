module Solution

open Given
open System

let private isAsciiDigit (c: char) =
    c >= '0' && c <= '9'

let private isAsciiUpper (c: char) =
    c >= 'A' && c <= 'Z'

let private allDigits (text: string) =
    text |> Seq.forall isAsciiDigit

let private allUpper (text: string) =
    text |> Seq.forall isAsciiUpper

type AccountNumber = private AccountNumber of string

module AccountNumber =
    let value (AccountNumber text) : string =
        text

    let create (text: string) : Result<AccountNumber, string> =
        if not (isNull text) && text.Length = 8 && allDigits text then
            Ok (AccountNumber text)
        else
            Error "Account number must contain exactly 8 ASCII digits."

type Currency = private Currency of string

module Currency =
    let value (Currency text) : string =
        text

    let create (text: string) : Result<Currency, string> =
        if not (isNull text) && text.Length = 3 && allUpper text then
            Ok (Currency text)
        else
            Error "Currency must contain exactly 3 letters A to Z."

type CheckedItem = private CheckedItem of decimal * Currency

type CheckedClaim = private CheckedClaim of AccountNumber * CheckedItem list

type ConvertedClaim = private ConvertedClaim of AccountNumber * decimal list

let private parseAmount (text: string) : decimal option =
    if isNull text then
        None
    else
        let dot = text.IndexOf('.')
        let integerPart =
            if dot < 0 then text else text.Substring(0, dot)
        let fractionPart =
            if dot < 0 then None else Some (text.Substring(dot + 1))

        if integerPart.Length < 1 || integerPart.Length > 6 || not (allDigits integerPart) then
            None
        else
            let validFraction =
                match fractionPart with
                | None -> true
                | Some fraction -> fraction.Length = 2 && allDigits fraction

            if not validFraction then
                None
            else
                let whole =
                    integerPart
                    |> Seq.fold (fun value c -> value * 10m + decimal (int c - int '0')) 0m
                let fraction =
                    match fractionPart with
                    | None -> 0m
                    | Some value ->
                        decimal (int value.[0] - int '0') * 10m + decimal (int value.[1] - int '0')
                let cents = whole * 100m + fraction
                if cents > 0m then Some (cents / 100m) else None

let private validateItem number (item: ItemForm) =
    let amountResult =
        match parseAmount item.Amount with
        | Some amount -> Ok amount
        | None -> Error (InvalidAmount number)

    let currencyResult =
        match Currency.create item.Currency with
        | Ok currency -> Ok currency
        | Error _ -> Error (InvalidCurrency number)

    let amountProblems =
        match amountResult with
        | Ok _ -> []
        | Error problem -> [problem]

    let currencyProblems =
        match currencyResult with
        | Ok _ -> []
        | Error problem -> [problem]

    let problems = amountProblems @ currencyProblems

    match amountResult, currencyResult with
    | Ok amount, Ok currency -> Ok (CheckedItem(amount, currency))
    | _ -> Error problems

let check (form: ClaimForm) : Result<CheckedClaim, FormProblem list> =
    let accountResult = AccountNumber.create form.Account
    let accountProblems =
        match accountResult with
        | Ok _ -> []
        | Error _ -> [InvalidAccount]

    let itemResults =
        form.Items
        |> List.mapi (fun index item -> validateItem (index + 1) item)

    let itemProblems =
        itemResults
        |> List.collect (fun result ->
            match result with
            | Ok _ -> []
            | Error problems -> problems)

    let problems =
        accountProblems
        @ (if List.isEmpty form.Items then [NoItems] else [])
        @ itemProblems

    match accountResult, problems with
    | Ok account, [] ->
        let items =
            itemResults
            |> List.choose (fun result ->
                match result with
                | Ok item -> Some item
                | Error _ -> None)
        Ok (CheckedClaim(account, items))
    | _ ->
        Error problems

let convert (rates: Map<Currency, decimal>) (claim: CheckedClaim) : Result<ConvertedClaim, Currency list> =
    let (CheckedClaim(account, items)) = claim

    let rec loop remaining missing converted =
        match remaining with
        | [] ->
            if List.isEmpty missing then
                Ok (ConvertedClaim(account, List.rev converted))
            else
                Error (List.rev missing)
        | CheckedItem(amount, currency) :: rest ->
            match Map.tryFind currency rates with
            | Some rate ->
                loop rest missing ((amount * rate) :: converted)
            | None ->
                let missing =
                    if List.contains currency missing then missing
                    else currency :: missing
                loop rest missing converted

    loop items [] []

let total (claim: ConvertedClaim) : decimal =
    let (ConvertedClaim(_, amounts)) = claim
    amounts
    |> List.sumBy (fun amount ->
        Decimal.Round(amount, 2, MidpointRounding.AwayFromZero))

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
            | Error currencies ->
                return Error (UnknownCurrencies currencies)
            | Ok converted ->
                let (ConvertedClaim(account, _)) = converted
                let amount = total converted
                let! payment = pay account amount
                match payment with
                | Ok number ->
                    let receipt : Receipt = { Number = number; Total = amount }
                    return Ok receipt
                | Error reason ->
                    return Error (PaymentRefused reason)
    }
