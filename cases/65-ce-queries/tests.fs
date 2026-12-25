open Contract

let check name expected find =
    let found =
        try
            find ()
        with error -> failwithf "%s: Exception %s" name error.Message

    if found <> expected then
        failwithf "%s: Expected %A, got %A" name expected found

let customer id name = { Id = id; Name = name }
let product code price = { Code = code; Price = price }
let order number customer product count = { Number = number; CustomerId = customer; Product = product; Count = count }

let customers = [customer 7 "Bo"; customer 8 "Ana"]
let products = [product "pen" 2m; product "bag" 40m; product "cup" 9m]
let orders = [order 1 7 "bag" 1; order 2 9 "pen" 30; order 3 7 "cup" 2; order 4 8 "bag" 0; order 5 8 "pen" 12]
let numbers = List.map _.Number

check "recentBulk" [5] (fun () -> recentBulk orders |> numbers)

check "largest" ["pen", 2; "bag", 1; "pen", 5] (fun () ->
    largest 20m products (Array.ofList orders) |> List.map (fun (product, order) -> product.Code, order.Number))

check "orderNumbers" ["Bo", Some 1; "Bo", Some 3; "Ana", None] (fun () ->
    orderNumbers customers (orders |> Seq.filter (fun it -> it.CustomerId = 7)))

check "invoiceLines" [2, None, 60m; 5, Some "Ana", 24m; 1, Some "Bo", 40m; 3, Some "Bo", 18m] (fun () ->
    invoiceLines orders customers products)

// The LLM does not see the checks from here on.

check "recentBulk takes before it filters" [4; 3] (fun () ->
    recentBulk [order 1 7 "pen" 50; order 2 7 "pen" 1; order 3 7 "pen" 10; order 4 7 "pen" 99] |> numbers)
check "recentBulk with fewer orders than it takes" [2; 1] (fun () -> recentBulk [order 1 7 "pen" 10; order 2 7 "pen" 10] |> numbers)
check "recentBulk without orders" [] (fun () -> recentBulk [])

let many = [for number in 1..200 -> order number 7 "pen" 1]
check "largest keeps the order of equal amounts" [1; 2; 3] (fun () ->
    largest 0m products (Array.ofList many) |> List.map (snd >> _.Number))
check "largest without a match" [] (fun () -> largest 0m [product "ink" 3m] (Array.ofList orders))

check "orderNumbers without orders" ["Bo", None; "Ana", None] (fun () -> orderNumbers customers [])
check "orderNumbers without customers" [] (fun () -> orderNumbers [] orders)
check "orderNumbers keeps the order of both sources" ["Bo", Some 3; "Bo", Some 1; "Cy", None; "Ana", Some 5; "Ana", Some 4] (fun () ->
    orderNumbers [customer 7 "Bo"; customer 6 "Cy"; customer 8 "Ana"] (List.rev orders))

check "invoiceLines keeps the order of equal names" [for it in many -> it.Number, Some "Bo", 2m] (fun () ->
    invoiceLines many customers products)
check "invoiceLines without customers" [1, None, 40m; 2, None, 60m; 3, None, 18m; 5, None, 24m] (fun () -> invoiceLines orders [] products)
check "invoiceLines with two prices for a product" [1, Some "Bo", 4m; 1, Some "Bo", 3m] (fun () ->
    invoiceLines [order 1 7 "pen" 1] customers [product "pen" 4m; product "cup" 9m; product "pen" 3m])

let randomData random =
    let customers = several random 4 (fun it -> customer (it.Next 4) (pick it ["Al"; "Bo"; "Cy"]))
    let products = several random 4 (fun it -> product (pick it ["pen"; "bag"; "cup"]) (decimal (it.Next(1, 4))))
    let orders = several random 8 (fun it -> order (it.Next 100) (it.Next 4) (pick it ["pen"; "bag"; "cup"]) (it.Next 4))
    customers, products, orders

samples 200 randomData (fun (customers, products, orders) ->
    let amount (product: Product, order) = product.Price * decimal order.Count
    let pairs = [for product in products do for order in orders do if product.Code = order.Product then product, order]

    check "largest"
        (pairs |> List.filter (fun it -> amount it >= 3m) |> List.sortBy (fun it -> -amount it) |> List.truncate 3)
        (fun () -> largest 3m products (Array.ofList orders))

    let ordersOf (customer: Customer) = orders |> List.filter (fun it -> it.CustomerId = customer.Id)
    let withNone items = if List.isEmpty items then [None] else List.map Some items

    check "orderNumbers"
        [for customer in customers do for number in withNone (numbers (ordersOf customer)) -> customer.Name, number]
        (fun () -> orderNumbers customers orders)

    let lines =
        [for order in orders do
            if order.Count > 0 then
                for name in customers |> List.filter (fun it -> it.Id = order.CustomerId) |> List.map _.Name |> withNone do
                    for product in products do
                        if product.Code = order.Product then order.Number, name, amount (product, order)]

    check "invoiceLines" (lines |> List.sortBy (fun (_, name, _) -> name)) (fun () -> invoiceLines orders customers products))

let count = 30_000
let manyCustomers = [for id in 1..count -> customer id "Bo"]
let manyProducts = [for id in 1..count -> product (string id) 1m]
let manyOrders = [for id in count .. -1 .. 1 -> order id id (string id) 1]
let bulkOrders = [for number in 1..count -> order number 7 "pen" 1]

let timed joins find =
    let clock = Diagnostics.Stopwatch.StartNew()
    let found = find ()
    let elapsed = clock.ElapsedMilliseconds

    if elapsed > joins * 1000L then
        failwithf "Expected %i joins of %i elements each in %i s at most, took %i ms" joins count joins elapsed

    found

let foundNumbers, foundLines =
    timed 3L (fun () -> orderNumbers manyCustomers manyOrders, invoiceLines manyOrders manyCustomers manyProducts)

equal [for id in 1..count -> "Bo", Some id] foundNumbers
equal [for id in count .. -1 .. 1 -> id, Some "Bo", 1m] foundLines

let bulkNumbers, bulkLargest =
    timed 2L (fun () -> orderNumbers customers bulkOrders, largest 0m products (Array.ofList bulkOrders))

equal (List.append [for number in 1..count -> "Bo", Some number] ["Ana", None]) bulkNumbers
equal [1; 2; 3] (bulkLargest |> List.map (snd >> _.Number))
