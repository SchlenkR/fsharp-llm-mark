module Solution

open System
open System.Globalization
open Given

type AccountNumber = private AccountNumber of string

module AccountNumber =
    let create (text: string) : Result<AccountNumber, string> =
        let valid =
            not (isNull text)
            && text.Length = 8
            && text |> Seq.forall (fun c -> c >= '0' && c <= '9')
        if valid then Ok (AccountNumber text)
        else Error "An account number must contain exactly 8 ASCII digits."

    let value (AccountNumber text) = text

type Currency = private Currency of string

module Currency =
    let create (text: string) : Result<Currency, string> =
        let valid =
            not (isNull text)
            && text.Length = 3
            && text |> Seq.forall (fun c -> c >= 'A' && c <= 'Z')
        if valid then Ok (Currency text)
        else Error "A currency must contain exactly 3 letters A to Z."

    let value (Currency text) = text

type CheckedItem = private CheckedItem of amount: decimal * currency: Currency

type CheckedClaim = private CheckedClaim of account: AccountNumber * items: CheckedItem list

type ConvertedClaim = private ConvertedClaim of account: AccountNumber * amounts: decimal list

type ClaimError =
    | InvalidForm of FormProblem list
    | UnknownCurrencies of Currency list
    | PaymentRefused of reason: string

let private parseAmount (text: string) : decimal option =
    if isNull text then None
    else
        let point = text.IndexOf('.')
        let whole, fraction =
            if point < 0 then text, None
            else text.Substring(0, point), Some (text.Substring(point + 1))
        let digits (value: string) = value |> Seq.forall (fun c -> c >= '0' && c <= '9')
        let validWhole = whole.Length >= 1 && whole.Length <= 6 && digits whole
        let validFraction =
            match fraction with
            | None -> true
            | Some digitsText -> digitsText.Length = 2 && digits digitsText
        if validWhole && validFraction then
            let amount = Decimal.Parse(text, CultureInfo.InvariantCulture)
            if amount > 0m then Some amount else None
        else None

let check (form: ClaimForm) : Result<CheckedClaim, FormProblem list> =
    let account = AccountNumber.create form.Account
    let accountProblems =
        match account with
        | Ok _ -> []
        | Error _ -> [ InvalidAccount ]
    let noItemsProblem = if List.isEmpty form.Items then [ NoItems ] else []
    let parsedItems =
        form.Items
        |> List.mapi (fun index item ->
            index + 1, parseAmount item.Amount, Currency.create item.Currency)
    let itemProblems =
        parsedItems
        |> List.collect (fun (itemNumber, amount, currency) ->
            [ match amount with
              | None -> yield InvalidAmount itemNumber
              | Some _ -> ()
              match currency with
              | Error _ -> yield InvalidCurrency itemNumber
              | Ok _ -> () ])
    let problems = accountProblems @ noItemsProblem @ itemProblems
    if not (List.isEmpty problems) then Error problems
    else
        match account with
        | Error _ -> invalidOp "A validated account was invalid."
        | Ok accountNumber ->
            let items =
                parsedItems
                |> List.map (fun (_, amount, currency) ->
                    match amount, currency with
                    | Some value, Ok code -> CheckedItem(value, code)
                    | _ -> invalidOp "A validated item was invalid.")
            Ok (CheckedClaim(accountNumber, items))

let convert (rates: Map<Currency, decimal>) (claim: CheckedClaim) : Result<ConvertedClaim, Currency list> =
    let (CheckedClaim (account, items)) = claim
    let _, missingReversed =
        items
        |> List.fold (fun (seen, missing) (CheckedItem (_, currency)) ->
            if Map.containsKey currency rates || Set.contains currency seen then seen, missing
            else Set.add currency seen, currency :: missing) (Set.empty, [])
    let missing = List.rev missingReversed
    if not (List.isEmpty missing) then Error missing
    else
        let amounts =
            items
            |> List.map (fun (CheckedItem (amount, currency)) -> amount * Map.find currency rates)
        Ok (ConvertedClaim(account, amounts))

let total (claim: ConvertedClaim) : decimal =
    let (ConvertedClaim (_, amounts)) = claim
    amounts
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
            | Error currencies -> return Error (UnknownCurrencies currencies)
            | Ok converted ->
                let (ConvertedClaim (account, _)) = converted
                let amount = total converted
                let! payment = pay account amount
                match payment with
                | Error reason -> return Error (PaymentRefused reason)
                | Ok number -> return Ok { Number = number; Total = amount }
    }
