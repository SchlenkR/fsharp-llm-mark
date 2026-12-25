module Solution

open System
open Given

type AccountNumber =
    private AccountNumber of string

module AccountNumber =
    let value (AccountNumber s) : string = s

type Currency =
    private Currency of string

module Currency =
    let value (Currency s) : string = s

    let create (s: string) : Result<Currency, string> =
        if isNull s || s.Length <> 3 || not (s |> Seq.forall (fun c -> c >= 'A' && c <= 'Z')) then
            Error "Invalid currency"
        else
            Ok (Currency s)

type CheckedClaim =
    private CheckedClaim of AccountNumber * (decimal * Currency) list

type ConvertedClaim =
    private ConvertedClaim of AccountNumber * decimal list

type ClaimError =
    | InvalidForm of FormProblem list
    | UnknownCurrencies of Currency list
    | PaymentRefused of reason: string

let private isAsciiDigit (c: char) : bool = c >= '0' && c <= '9'

let private tryParseAccount (s: string) : AccountNumber option =
    if isNull s || s.Length <> 8 || not (s |> Seq.forall isAsciiDigit) then
        None
    else
        Some (AccountNumber s)

let private tryParseAmount (s: string) : decimal option =
    if isNull s || s.Length = 0 then
        None
    else
        let dotIndex = s.IndexOf('.')
        if dotIndex >= 0 then
            if s.IndexOf('.', dotIndex + 1) >= 0 then
                None
            else
                let intPart = s.Substring(0, dotIndex)
                let fracPart = s.Substring(dotIndex + 1)
                if intPart.Length < 1 || intPart.Length > 6 || fracPart.Length <> 2 then
                    None
                elif not (intPart |> Seq.forall isAsciiDigit) || not (fracPart |> Seq.forall isAsciiDigit) then
                    None
                else
                    let intValue =
                        intPart |> Seq.fold (fun acc c -> acc * 10 + (int c - int '0')) 0
                    let fracValue =
                        fracPart |> Seq.fold (fun acc c -> acc * 10 + (int c - int '0')) 0
                    let value = decimal intValue + decimal fracValue / 100m
                    if value > 0m then Some value else None
        else
            if s.Length < 1 || s.Length > 6 then
                None
            elif not (s |> Seq.forall isAsciiDigit) then
                None
            else
                let intValue =
                    s |> Seq.fold (fun acc c -> acc * 10 + (int c - int '0')) 0
                let value = decimal intValue
                if value > 0m then Some value else None

let check (form: ClaimForm) : Result<CheckedClaim, FormProblem list> =
    if isNull (form :> obj) then
        Error [ InvalidAccount; NoItems ]
    else
        let accountResult = tryParseAccount form.Account
        let accountProblems =
            match accountResult with
            | Some _ -> []
            | None -> [ InvalidAccount ]

        let items = if isNull (form.Items :> obj) then [] else form.Items

        if items.IsEmpty then
            Error (accountProblems @ [ NoItems ])
        else
            let itemProblems = ResizeArray<FormProblem>()
            let checkedItems = ResizeArray<decimal * Currency>()

            items
            |> List.iteri (fun index item ->
                let itemNumber = index + 1
                let amountResult =
                    if isNull (item :> obj) then None else tryParseAmount item.Amount

                let currencyResult =
                    if isNull (item :> obj) then Error "Invalid currency" else Currency.create item.Currency

                match amountResult with
                | Some _ -> ()
                | None -> itemProblems.Add(InvalidAmount itemNumber)

                match currencyResult with
                | Ok _ -> ()
                | Error _ -> itemProblems.Add(InvalidCurrency itemNumber)

                match amountResult, currencyResult with
                | Some amount, Ok currency -> checkedItems.Add((amount, currency))
                | _ -> ())

            if itemProblems.Count > 0 then
                Error (accountProblems @ List.ofSeq itemProblems)
            else
                match accountResult with
                | Some account -> Ok (CheckedClaim(account, List.ofSeq checkedItems))
                | None -> Error accountProblems

let convert (rates: Map<Currency, decimal>) (claim: CheckedClaim) : Result<ConvertedClaim, Currency list> =
    let (CheckedClaim(account, items)) = claim

    let missing =
        items
        |> List.fold
            (fun acc (_, currency) ->
                if Map.containsKey currency rates then
                    acc
                elif List.contains currency acc then
                    acc
                else
                    acc @ [ currency ])
            []

    if not missing.IsEmpty then
        Error missing
    else
        let convertedItems =
            items
            |> List.map (fun (amount, currency) -> amount * Map.find currency rates)

        Ok (ConvertedClaim(account, convertedItems))

let total (claim: ConvertedClaim) : decimal =
    let (ConvertedClaim(_, items)) = claim

    items
    |> List.map (fun amount -> System.Math.Round(amount, 2, MidpointRounding.AwayFromZero))
    |> List.sum

let submit
    (loadRates: Async<Map<Currency, decimal>>)
    (pay: AccountNumber -> decimal -> Async<Result<string, string>>)
    (form: ClaimForm)
    : Async<Result<Receipt, ClaimError>> =
    async {
        match check form with
        | Error problems -> return Error (InvalidForm problems)
        | Ok checkedClaim ->
            let! rates = loadRates

            match convert rates checkedClaim with
            | Error currencies -> return Error (UnknownCurrencies currencies)
            | Ok convertedClaim ->
                let (ConvertedClaim(account, _)) = convertedClaim
                let totalAmount = total convertedClaim
                let! paymentResult = pay account totalAmount

                match paymentResult with
                | Ok number -> return Ok { Number = number; Total = totalAmount }
                | Error reason -> return Error (PaymentRefused reason)
    }
