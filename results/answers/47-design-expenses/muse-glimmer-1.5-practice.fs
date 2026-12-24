module Solution

open Given
open System
open System.Globalization

type AccountNumber = private | AccountNumber of string

module AccountNumber =
    let value (AccountNumber s) = s
    let create (s: string) =
        if s.Length = 8 && s |> Seq.forall (fun c -> c >= '0' && c <= '9') then Ok (AccountNumber s)
        else Error "Invalid account number"

type Currency = private | Currency of string

module Currency =
    let value (Currency s) = s
    let create (s: string) =
        if s.Length = 3 && s |> Seq.forall (fun c -> c >= 'A' && c <= 'Z') then Ok (Currency s)
        else Error "Invalid currency"

type CheckedItem = private { Amount: decimal; Currency: Currency }

type CheckedClaim = private { Account: AccountNumber; Items: CheckedItem list }

type ConvertedClaim = private { Account: AccountNumber; Items: decimal list }

type ClaimError =
    | InvalidForm of FormProblem list
    | UnknownCurrencies of Currency list
    | PaymentRefused of reason: string

let private tryParseAmount (s: string) : decimal option =
    if String.IsNullOrEmpty s then None
    else
        let parts = s.Split('.')
        if parts.Length > 2 then None
        elif parts.Length = 1 then
            if parts.[0].Length >= 1 && parts.[0].Length <= 6 && parts.[0] |> Seq.forall (fun c -> c >= '0' && c <= '9') then
                match Decimal.TryParse(parts.[0], NumberStyles.Integer, CultureInfo.InvariantCulture) with
                | true, v when v > 0m -> Some v
                | _ -> None
            else None
        else
            let intPart, fracPart = parts.[0], parts.[1]
            if intPart.Length >= 1 && intPart.Length <= 6 && fracPart.Length = 2
               && intPart |> Seq.forall (fun c -> c >= '0' && c <= '9')
               && fracPart |> Seq.forall (fun c -> c >= '0' && c <= '9') then
                match Decimal.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture) with
                | true, v when v > 0m -> Some v
                | _ -> None
            else None

let check (form: ClaimForm) : Result<CheckedClaim, FormProblem list> =
    let accountResult = AccountNumber.create form.Account
    let accountProblems = match accountResult with Ok _ -> [] | Error _ -> [ InvalidAccount ]
    let itemProblems, items =
        form.Items
        |> List.indexed
        |> List.fold (fun (probs, items) (i, item) ->
            let idx = i + 1
            let amt = tryParseAmount item.Amount
            let cur = Currency.create item.Currency
            let p1 = match amt with Some _ -> [] | None -> [ InvalidAmount idx ]
            let p2 = match cur with Ok _ -> [] | Error _ -> [ InvalidCurrency idx ]
            let newItems =
                match amt, cur with
                | Some a, Ok c -> { Amount = a; Currency = c } :: items
                | _ -> items
            (probs @ p1 @ p2, newItems)
        ) ([], [])
    let itemsRev = List.rev items
    let allProblems =
        accountProblems @ (if form.Items.IsEmpty then [ NoItems ] else []) @ itemProblems
    // Note: NoItems should be after account, before items (none anyway). Order above matches.
    if allProblems.IsEmpty then
        match accountResult with
        | Ok acc -> Ok { Account = acc; Items = itemsRev }
        | Error _ -> Error allProblems
    else Error allProblems

let convert (rates: Map<Currency, decimal>) (claim: CheckedClaim) : Result<ConvertedClaim, Currency list> =
    let missing =
        claim.Items
        |> List.map (fun it -> it.Currency)
        |> List.filter (fun c -> not (Map.containsKey c rates))
        |> List.distinct
    if not missing.IsEmpty then Error missing
    else
        Ok { Account = claim.Account
             Items = claim.Items |> List.map (fun it -> it.Amount * rates.[it.Currency]) }

let total (claim: ConvertedClaim) : decimal =
    claim.Items
    |> List.map (fun v -> System.Decimal.Round(v, 2, MidpointRounding.AwayFromZero))
    |> List.sum

let submit (loadRates: Async<Map<Currency, decimal>>) (pay: AccountNumber -> decimal -> Async<Result<string, string>>) (form: ClaimForm) : Async<Result<Receipt, ClaimError>> =
    async {
        match check form with
        | Error problems -> return Error (InvalidForm problems)
        | Ok claim ->
            let! rates = loadRates
            match convert rates claim with
            | Error currencies -> return Error (UnknownCurrencies currencies)
            | Ok converted ->
                let t = total converted
                let! payment = pay claim.Account t
                match payment with
                | Ok number -> return Ok { Number = number; Total = t }
                | Error reason -> return Error (PaymentRefused reason)
    }
