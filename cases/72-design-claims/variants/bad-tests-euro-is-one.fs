module Solution

open System
open Given

type AccountNumber = private AccountNumber of string
type Currency = private Currency of string

type ClaimItem = private { Amount: decimal; Currency: Currency }
type CheckedClaim = private { Account: AccountNumber; Items: ClaimItem list }
type EuroClaim = private { Payee: AccountNumber; Euros: decimal list }

type ClaimError =
    | InvalidForm of FormProblem list
    | UnknownCurrencies of Currency list
    | PaymentRefused of reason: string

let private hasOnly length isAllowed (text: string) =
    text.Length = length && Seq.forall isAllowed text

module AccountNumber =
    let value (AccountNumber text) = text

    let create text =
        if hasOnly 8 Char.IsAsciiDigit text then Ok (AccountNumber text) else Error InvalidAccount

module Currency =
    let value (Currency text) = text

    let create text =
        if hasOnly 3 Char.IsAsciiLetterUpper text then Ok (Currency text) else Error $"'{text}' is no currency code"

let private readAmount (text: string) =
    let isNumber lowest highest (part: string) =
        part.Length >= lowest && part.Length <= highest && Seq.forall Char.IsAsciiDigit part

    let amount =
        match text.Split '.' with
        | [| whole |] when isNumber 1 6 whole -> decimal (int whole)
        | [| whole; cents |] when isNumber 1 6 whole && isNumber 2 2 cents -> decimal (int whole) + decimal (int cents) / 100m
        | _ -> 0m

    if amount > 0m then Some amount else None

let private both first second =
    match first, second with
    | Ok a, Ok b -> Ok (a, b)
    | Error a, Error b -> Error (a @ b)
    | Error problems, Ok _
    | Ok _, Error problems -> Error problems

let private checkItem index (item: ItemForm) =
    let number = index + 1

    let amount =
        match readAmount item.Amount with
        | Some amount -> Ok amount
        | None -> Error [InvalidAmount number]

    let currency = Currency.create item.Currency |> Result.mapError (fun _ -> [InvalidCurrency number])
    both amount currency |> Result.map (fun (amount, currency) -> { Amount = amount; Currency = currency })

let private checkItems items =
    match items with
    | [] -> Error [NoItems]
    | _ ->
        List.foldBack
            (fun item rest -> both item rest |> Result.map List.Cons)
            (List.mapi checkItem items)
            (Ok [])

let check (form: ClaimForm) =
    both
        (AccountNumber.create form.Account |> Result.mapError List.singleton)
        (checkItems form.Items)
    |> Result.map (fun (account, items) -> { Account = account; Items = items })

let convert (rates: Map<Currency, decimal>) claim =
    let currencies = claim.Items |> List.map _.Currency |> List.distinct

    match currencies |> List.filter (fun it -> not (rates.ContainsKey it)) with
    | [] ->
        let toEuros item = Math.Round(item.Amount * (if Currency.value item.Currency = "EUR" then 1m else rates[item.Currency]), 2, MidpointRounding.AwayFromZero)
        Ok { Payee = claim.Account; Euros = List.map toEuros claim.Items }
    | unknown -> Error unknown

let total claim = List.sum claim.Euros

let private payClaim pay claim =
    async {
        let amount = total claim
        let! answer = pay claim.Payee amount

        return
            answer
            |> Result.map (fun number -> { Number = number; Total = amount })
            |> Result.mapError PaymentRefused
    }

let submit loadRates pay form =
    async {
        match check form with
        | Error problems -> return Error (InvalidForm problems)
        | Ok claim ->
            let! rates = loadRates

            match convert rates claim with
            | Error currencies -> return Error (UnknownCurrencies currencies)
            | Ok converted -> return! payClaim pay converted
    }
