Write the path of an expense claim from the web form to the payment, in three steps: check the form, convert the amounts, pay.

AccountNumber and Currency are types of your own, each with a module of the same name. AccountNumber.value and Currency.value return the text, Currency.create takes a text and returns a Result with the Currency. Its error is up to you.

- check takes a ClaimForm and returns a Result with the checked claim or a FormProblem list. All problems are reported in the order of the form: the account first, then item by item, within an item the amount before the currency. Items are numbered from 1.
- An account number has exactly 8 ASCII digits. A currency has exactly 3 letters A to Z. An amount has one to six ASCII digits, optionally followed by a point and exactly two more digits. It is greater than zero.
- convert takes the exchange rates as a Map<Currency, decimal> and a checked claim as curried arguments. A rate says how many euros one unit is worth. The result holds the claim in euros, or the list of all currencies without a rate, each once, in the order of the form. EUR needs a rate like any other currency.
- total returns the sum of a converted claim as decimal. Each item is rounded to two decimals before adding, a half away from zero.
- submit takes three curried arguments: loadRates of type Async<Map<Currency, decimal>>, pay of type AccountNumber -> decimal -> Async<Result<string, string>> and a ClaimForm. It returns Async<Result<Receipt, ClaimError>>. pay gets the total and answers with a receipt number or the reason for a refusal.
- ClaimError is a union of your own with the cases InvalidForm of FormProblem list, UnknownCurrencies of Currency list and PaymentRefused of reason: string.
- submit loads the rates once, and only for a valid form. It pays once, and only if all amounts could be converted. Nothing happens before the returned Async is started.

check, convert and total are pure. Converting a form that was not checked and asking for the total of a claim that was not converted must not compile. Other files have no way to build an AccountNumber, a Currency, a checked or a converted claim except through create and these steps. The names and the structure of the two claim types are up to you.

This file is compiled before yours. Open it and do not repeat its types:

```fsharp
module Given

type ItemForm = {
    Amount: string
    Currency: string
}

type ClaimForm = {
    Account: string
    Items: ItemForm list
}

type FormProblem =
    | InvalidAccount
    | NoItems
    | InvalidAmount of item: int
    | InvalidCurrency of item: int

type Receipt = {
    Number: string
    Total: decimal
}
```
