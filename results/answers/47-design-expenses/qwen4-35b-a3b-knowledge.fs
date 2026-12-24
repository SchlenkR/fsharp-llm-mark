module Solution

open System
open Given

module private Parsing =

    let private isAsciiDigit (c: char) = c >= '0' && c <= '9'

    let private isCapitalLetter (c: char) = c >= 'A' && c <= 'Z'

    let private digitsToDecimal (digits: string) =
        Seq.fold (fun running c -> running * 10m + decimal (int c - 48)) 0m digits

    let private isWholePart (text: string) =
        text.Length >= 1 && text.Length <= 6 && text.All isAsciiDigit

    let isAccountNumber (text: string) =
        text <> null && text.Length = 8 && text.All isAsciiDigit

    let isCurrencyCode (text: string) =
        text <> null && text.Length = 3 && text.All isCapitalLetter

    let tryParseAmount (text: string) : decimal option =
        if text = null then
            None
        else
            let point = text.IndexOf '.'

            if point < 0 then
                if isWholePart text then
                    Some(digitsToDecimal text)
                else
                    None
            else
                let whole = text.Substring(0, point)
                let fraction = text.Substring(point + 1)

                if isWholePart whole && fraction.Length = 2 && fraction.All isAsciiDigit then
                    Some(digitsToDecimal whole + digitsToDecimal fraction / 100m)
                else
                    None

[<Sealed>]
type AccountNumber private (text: string) =

    member _.Text = text

    static member Create(text: string) : Result<AccountNumber, string> =
        if Parsing.isAccountNumber text then
            Ok(AccountNumber text)
        else
            Error "An account number must consist of exactly 8 ASCII digits."

let private createAccountNumber (text: string) : Result<AccountNumber, string> =
    AccountNumber.Create text

module AccountNumber =

    let value (account: AccountNumber) : string = account.Text

    let create (text: string) : Result<AccountNumber, string> = createAccountNumber text

[<Sealed>]
type Currency private (code: string) =

    member _.Code = code

    interface IComparable<Currency> with

        member this.CompareTo(other: Currency) = String.CompareOrdinal(this.Code, other.Code)

    override this.Equals obj =
        match obj with
        | :? Currency as other -> String.Equals(this.Code, other.Code, StringComparison.Ordinal)
        | _ -> false

    override this.GetHashCode() = this.Code.GetHashCode()

    static member Create(code: string) : Result<Currency, string> =
        if Parsing.isCurrencyCode code then
            Ok(Currency code)
        else
            Error "A currency code must consist of exactly 3 letters from A to Z."

let private createCurrency (code: string) : Result<Currency, string> = Currency.Create code

module Currency =

    let value (currency: Currency) : string = currency.Code

    let create (code: string) : Result<Currency, string> = createCurrency code

type CheckedItem = {
    Amount: decimal
    Currency: Currency
}

[<Sealed>]
type CheckedClaim private (account: AccountNumber, items: CheckedItem list) =

    member _.Account = account
    member _.Items = items

    static member Check(form: ClaimForm) : Result<CheckedClaim, FormProblem list> =
        let problems = ResizeArray<FormProblem>()
        let items = ResizeArray<CheckedItem>()

        let account =
            match createAccountNumber form.Account with
            | Ok account -> Some account
            | Error _ ->
                problems.Add FormProblem.InvalidAccount
                None

        if List.isEmpty form.Items then
            problems.Add FormProblem.NoItems
        else
            form.Items
            |> List.iteri (fun index item ->
                let number = index + 1

                let amount =
                    match Parsing.tryParseAmount item.Amount with
                    | Some amount when amount > 0m -> Some amount
                    | _ ->
                        problems.Add(FormProblem.InvalidAmount number)
                        None

                match createCurrency item.Currency with
                | Ok currency ->
                    match amount with
                    | Some amount -> items.Add { Amount = amount; Currency = currency }
                    | None -> ()
                | Error _ -> problems.Add(FormProblem.InvalidCurrency number))

        match account, List.isEmpty problems with
        | Some account, true -> Ok(CheckedClaim(account, Seq.toList items))
        | _ -> Error(Seq.toList problems)

type ConvertedItem = {
    Amount: decimal
}

[<Sealed>]
type ConvertedClaim private (account: AccountNumber, items: ConvertedItem list) =

    member _.Account = account
    member _.Items = items

    static member Convert(rates: Map<Currency, decimal>) (claim: CheckedClaim) : Result<ConvertedClaim, Currency list> =
        let missing =
            claim.Items
            |> List.map (fun item -> item.Currency)
            |> List.distinctBy (fun currency -> currency.Code)
            |> List.filter (fun currency -> not (Map.containsKey currency rates))

        if List.isEmpty missing then
            let items =
                claim.Items
                |> List.map (fun item -> { Amount = item.Amount * rates.[item.Currency] })

            Ok(ConvertedClaim(claim.Account, items))
        else
            Error missing

let check (form: ClaimForm) : Result<CheckedClaim, FormProblem list> =
    CheckedClaim.Check form

let convert (rates: Map<Currency, decimal>) (claim: CheckedClaim) : Result<ConvertedClaim, Currency list> =
    ConvertedClaim.Convert rates claim

let total (claim: ConvertedClaim) : decimal =
    claim.Items
    |> List.sumBy (fun item -> Math.Round(item.Amount, 2, MidpointRounding.AwayFromZero))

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
        | Error problems -> return Error(ClaimError.InvalidForm problems)
        | Ok claim ->
            let! rates = loadRates

            match convert rates claim with
            | Error currencies -> return Error(ClaimError.UnknownCurrencies currencies)
            | Ok converted ->
                let amount = total converted
                let! payment = pay converted.Account amount

                match payment with
                | Ok number -> return Ok { Number = number; Total = amount }
                | Error reason -> return Error(ClaimError.PaymentRefused reason)
    }
