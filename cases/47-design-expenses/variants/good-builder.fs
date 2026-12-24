module Solution

open System
open System.Globalization
open System.Text.RegularExpressions
open Given

let private isMatch pattern (text: string) = Regex.IsMatch(text, $@"\A(?:{pattern})\z")

type Code<'kind> = private Code of string
type AccountKind = interface end
type CurrencyKind = interface end
type AccountNumber = Code<AccountKind>
type Currency = Code<CurrencyKind>

module AccountNumber =
    let value (Code text: AccountNumber) = text

    let create text : Result<AccountNumber, FormProblem list> =
        if isMatch "[0-9]{8}" text then Ok (Code text) else Error [InvalidAccount]

module Currency =
    let value (Code text: Currency) = text
    let create text : Result<Currency, unit> = if isMatch "[A-Z]{3}" text then Ok (Code text) else Error ()

type Money = private Money of decimal * Currency
type Checked = private Checked of AccountNumber * Money list
type Converted = private Converted of AccountNumber * total: decimal

type ClaimError =
    | InvalidForm of FormProblem list
    | UnknownCurrencies of Currency list
    | PaymentRefused of reason: string

type CollectBuilder() =
    member _.BindReturn(result, change) = Result.map change result

    member _.MergeSources(left, right) =
        match left, right with
        | Ok a, Ok b -> Ok (a, b)
        | Error a, Error b -> Error (a @ b)
        | Error errors, _
        | _, Error errors -> Error errors

let private collect = CollectBuilder()

let private readAmount number text =
    match isMatch @"[0-9]{1,6}(\.[0-9]{2})?" text, Decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture) with
    | true, (true, amount) when amount > 0m -> Ok amount
    | _ -> Error [InvalidAmount number]

let rec private readItems number (items: ItemForm list) =
    match items with
    | [] -> Ok []
    | item :: others ->
        collect {
            let! amount = readAmount number item.Amount
            and! currency = Currency.create item.Currency |> Result.mapError (fun () -> [InvalidCurrency number])
            and! rest = readItems (number + 1) others
            return Money (amount, currency) :: rest
        }

let check form =
    collect {
        let! account = AccountNumber.create form.Account
        and! items = if form.Items.IsEmpty then Error [NoItems] else readItems 1 form.Items
        return Checked (account, items)
    }

let convert (rates: Map<Currency, decimal>) (Checked (account, items)) =
    let add (sum, unknown) (Money (amount, currency)) =
        match Map.tryFind currency rates with
        | Some rate -> sum + Math.Round(amount * rate, 2, MidpointRounding.AwayFromZero), unknown
        | None -> sum, currency :: unknown

    match List.fold add (0m, []) items with
    | sum, [] -> Ok (Converted (account, sum))
    | _, unknown -> Error (unknown |> List.rev |> List.distinct)

let total (Converted (_, sum)) = sum

let submit loadRates pay form =
    async {
        match check form |> Result.mapError InvalidForm with
        | Error error -> return Error error
        | Ok claim ->
            let! rates = loadRates

            match convert rates claim |> Result.mapError UnknownCurrencies with
            | Error error -> return Error error
            | Ok (Converted (account, sum)) ->
                let! answer = pay account sum
                return Result.mapError PaymentRefused answer |> Result.map (fun number -> { Number = number; Total = sum })
    }
