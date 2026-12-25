module Solution

open Given
open System

type Currency private { Code: string }

module Currency =
    let value (c: Currency) = c.Code

    let create (text: string) : Result<Currency, string> =
        if text.Length = 3 && Seq.forall (fun ch -> ch >= 'A' && ch <= 'Z') text then
            Ok { Code = text }
        else
            Error "A currency code must be exactly three letters from A to Z."

type AccountNumber private { Value: string }

module AccountNumber =
    let value (a: AccountNumber) = a.Value

type CheckedItem private { Amount: decimal; Currency: Currency }

type CheckedClaim private { Account: AccountNumber; Items: CheckedItem list }

type ConvertedClaim private { Account: AccountNumber; Items: decimal list }

type ClaimError =
    | InvalidForm of FormProblem list
    | UnknownCurrencies of Currency list
    | PaymentRefused of reason: string

let private isAsciiDigit (ch: char) = ch >= '0' && ch <= '9'

let private isWholePart (s: string) =
    s.Length >= 1 && s.Length <= 6 && Seq.forall isAsciiDigit s

let private isFractionPart (s: string) =
    s.Length = 2 && Seq.forall isAsciiDigit s

let private digitsValue (s: string) : int =
    Seq.fold (fun acc ch -> acc * 10 + (int ch - int '0')) 0 s

let private parseAccount (text: string) : AccountNumber option =
    if text.Length = 8 && Seq.forall isAsciiDigit text then
        Some { Value = text }
    else
        None

let private parseAmount (text: string) : decimal option =
    let dot = text.IndexOf('.')
    if dot < 0 then
        if isWholePart text then
            let amount = decimal (digitsValue text)
            if amount > 0m then Some amount else None
        else
            None
    else
        let whole = text.Substring(0, dot)
        let fraction = text.Substring(dot + 1)
        if isWholePart whole && isFractionPart fraction then
            let amount = decimal (digitsValue whole) + decimal (digitsValue fraction) / 100m
            if amount > 0m then Some amount else None
        else
            None

let check (form: ClaimForm) : Result<CheckedClaim, FormProblem list> =
    let problems = ResizeArray<FormProblem>()

    let accountOpt =
        match parseAccount form.Account with
        | Some a -> Some a
        | None ->
            problems.Add FormProblem.InvalidAccount
            None

    let itemsOpt =
        if List.isEmpty form.Items then
            problems.Add FormProblem.NoItems
            None
        else
            let rec loop (index: int) (acc: CheckedItem list) (rest: ItemForm list) : CheckedItem list option =
                match rest with
                | [] -> Some (List.rev acc)
                | item :: tail ->
                    let number = index + 1
                    let amount = parseAmount item.Amount
                    let currency = Currency.create item.Currency
                    let amountOk =
                        match amount with
                        | Some _ -> true
                        | None -> false
                    let currencyOk =
                        match currency with
                        | Ok _ -> true
                        | Error _ -> false
                    if not amountOk then problems.Add (FormProblem.InvalidAmount number)
                    if not currencyOk then problems.Add (FormProblem.InvalidCurrency number)
                    match amount, currency with
                    | Some a, Ok c -> loop number ({ Amount = a; Currency = c } :: acc) tail
                    | _ -> loop number acc tail
            loop 0 [] form.Items

    match accountOpt, itemsOpt with
    | Some account, Some items when problems.Count = 0 ->
        Ok { Account = account; Items = items }
    | _ ->
        Error (List.ofSeq problems)

let convert (rates: Map<Currency, decimal>) (claim: CheckedClaim) : Result<ConvertedClaim, Currency list> =
    let unknowns =
        claim.Items
        |> List.map (fun (item: CheckedItem) -> item.Currency)
        |> List.fold (fun (acc: Currency list) (currency: Currency) ->
            if Map.containsKey currency rates then acc
            elif List.contains currency acc then acc
            else currency :: acc)
        []
        |> List.rev

    match unknowns with
    | [] ->
        let items =
            List.map (fun (item: CheckedItem) -> item.Amount * Map.find item.Currency rates) claim.Items
        Ok { Account = claim.Account; Items = items }
    | _ -> Error unknowns

let total (claim: ConvertedClaim) : decimal =
    claim.Items
    |> List.fold (fun acc euro -> acc + Decimal.Round(euro, 2, MidpointRounding.AwayFromZero)) 0m

let submit (loadRates: Async<Map<Currency, decimal>>)
           (pay: AccountNumber -> decimal -> Async<Result<string, string>>)
           (form: ClaimForm) : Async<Result<Receipt, ClaimError>> =
    async {
        match check form with
        | Error problems -> return Error (InvalidForm problems)
        | Ok checked ->
            let! rates = loadRates
            match convert rates checked with
            | Error unknowns -> return Error (UnknownCurrencies unknowns)
            | Ok converted ->
                let sum = total converted
                let! payment = pay converted.Account sum
                match payment with
                | Ok number -> return Ok { Number = number; Total = sum }
                | Error reason -> return Error (PaymentRefused reason)
    }
