open Given

let form account items : ClaimForm =
    { Account = account; Items = [for amount, currency in items -> { Amount = amount; Currency = currency }] }

let problems it =
    match check it with
    | Ok _ -> []
    | Error found -> found

let rates = Contract.rates ["EUR", 1m; "USD", 0.875m; "JPY", 0.0065m]
let good = form "12345678" ["100", "EUR"; "19.90", "USD"; "2.00", "USD"; "1000", "JPY"]

equal [] (problems good)
equal (Some 125.66m) (Contract.preview rates good)
equal (Some 0.03m) (Contract.preview (Contract.rates ["ABC", 0.005m]) (form "00000000" ["1", "ABC"; "1", "ABC"; "1.00", "ABC"]))
equal None (Contract.preview rates (form "12345678" ["1", "CHF"]))

// The LLM does not see the checks from here on.

equal [InvalidAccount; NoItems] (problems (form "" []))
equal
    [InvalidAccount; InvalidAmount 1; InvalidCurrency 1; InvalidAmount 3; InvalidCurrency 4]
    (problems (form "1234" ["x", "eur"; "1", "EUR"; "0.00", "EUR"; "1", "EURO"]))

for account in [""; "1234567"; "123456789"; "1234567x"; " 2345678"; "1234567\n"; "1234567\u0663"] do
    equal (account, [InvalidAccount]) (account, problems (form account ["1", "EUR"]))

for amount in [""; "0"; "0.00"; "-1"; "+1"; "1,00"; "1.0"; "1.000"; ".50"; "1."; " 1"; "1 "; "1234567"; "1e3"; "\u0663"] do
    equal (amount, [InvalidAmount 1]) (amount, problems (form "12345678" [amount, "EUR"]))

for amount, expected in ["1", 1m; "0.01", 0.01m; "007", 7m; "999999.99", 999999.99m] do
    equal (amount, Some expected) (amount, Contract.preview rates (form "12345678" [amount, "EUR"]))

for currency in [""; "eur"; "EU"; "EURO"; "E1R"; "ÄÖÜ"; "EUR "] do
    equal (currency, [InvalidCurrency 1]) (currency, problems (form "12345678" ["1", currency]))

let run answer it =
    let events = ResizeArray<string>()

    let load =
        async {
            events.Add "rates"
            return rates
        }

    let pay account amount =
        events.Add $"called {AccountNumber.value account}"
        async {
            events.Add(String.Format(Globalization.CultureInfo.InvariantCulture, "paid {0:0.00}", (amount: decimal)))
            return answer
        }

    let work = Contract.send load pay it
    equal 0 events.Count
    let result = Async.RunSynchronously(work, timeout = 5000)
    result, List.ofSeq events

equal (Ok { Number = "R-1"; Total = 125.66m }, ["rates"; "called 12345678"; "paid 125.66"]) (run (Ok "R-1") good)
equal (Error (PaymentRefused "limit"), ["rates"; "called 12345678"; "paid 125.66"]) (run (Error "limit") good)
equal (Error (InvalidForm [NoItems]), []) (run (Ok "R-1") (form "12345678" []))

match run (Ok "R-1") (form "12345678" ["1", "CHF"; "1", "EUR"; "1", "GBP"; "2", "CHF"]) with
| Error (UnknownCurrencies found), events -> equal (["CHF"; "GBP"], ["rates"]) (List.map Currency.value found, events)
| other -> failwithf "Expected unknown currencies, got %A" other

let orFail result =
    match result with
    | Ok value -> value
    | Error error -> failwithf "Expected a value, got %A" error

let claim = check good |> orFail
let converted = convert rates claim |> orFail

let guarded = [
    "AccountNumber", typeof<AccountNumber>
    "Currency", typeof<Currency>
    "checked claim", typeOf claim
    "converted claim", typeOf converted
]

for name, target in guarded do
    equal (name, [], []) (name, openings target, leaks target)

// pay gets exactly the total, EUR has a rate like any other currency, missing currencies keep the order of the form.
let paid = ref 0m

let payExactly (_: AccountNumber) amount =
    async {
        paid.Value <- amount
        return Ok "R-2"
    }

let higher = Contract.rates ["EUR", 1.1m]
equal (Ok { Number = "R-2"; Total = 11m }) (Async.RunSynchronously(Contract.send (async.Return higher) payExactly (form "12345678" ["10", "EUR"]), timeout = 5000))
equal 11m paid.Value

match convert higher (check (form "12345678" ["1", "USD"; "1", "CHF"; "1", "USD"; "1", "ABC"]) |> orFail) with
| Error found -> equal ["USD"; "CHF"; "ABC"] (List.map Currency.value found)
| Ok _ -> failwith "Expected unknown currencies"
