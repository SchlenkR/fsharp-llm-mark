open Contract

let product code price = { Code = code; Price = price }
let order number item count = { Number = number; Item = item; Count = count }
let customer number name = { Order = number; Name = name }

let products = [product "pen" 2m; product "bag" 40m; product "cup" 9m; product "ink" 2m; product "pad" 5m]
equal ["pen"; "ink"; "pad"] (cheap products |> List.map _.Code)
equal [] (cheap [])

let orders = [order 1 "bag" 1; order 2 "pen" 0; order 3 "pen" 30; order 4 "cup" 2; order 5 "gone" 9]
let customers = seq { customer 4 "Cy"; customer 3 "Bo"; customer 1 "Di"; customer 3 "Al" }
equal ["Al", 60m; "Bo", 60m; "Di", 40m] (large 20m orders (Array.ofList products) customers)
equal ["bag", [orders[0]]; "pen", [orders[1]; orders[2]]; "cup", [orders[3]]; "gone", [orders[4]]] (byItem orders)

// The LLM does not see the checks from here on.

// The operations work in the order in which they are written.
equal [3; 1] (table { for n in [3; 1; 2] do
                      take 2
                      where (n > 0) })
equal [1; 3] (table { for n in [3; 1; 2] do
                      take 2
                      sortBy n })
equal ["1a"; "1b"; "2a"; "2b"] (table { for n in [1; 2] do
                                        join letter in ["a"; "b"] on (n / 10 = letter.Length - 1)
                                        select $"{n}{letter}" })
equal [true, [(1, 11); (3, 13)]; false, [(2, 12)]] (table { for n in seq { 1..3 } do
                                                            join m in seq { 11..13 } on (n = m - 10)
                                                            groupBy (n % 2 = 1) })
equal [1, "b"; 1, "a"] (table { for pair in [2, "x"; 1, "b"; 1, "a"] do
                                sortBy (fst pair)
                                take 2 })

let reads = ref 0
let once = seq { reads.Value <- reads.Value + 1
                 yield! [1; 2; 3] }
equal [1; 2; 3] (table { for n in [1; 2; 3] do
                         join m in once on (n = m)
                         select m })
equal 1 reads.Value

let backwards = List.rev [1..20_000]
let clock = Diagnostics.Stopwatch.StartNew()
equal 20_000 (table { for n in [1..20_000] do
                      join m in backwards on (n = m)
                      select (n + m) }).Length
equal true (clock.ElapsedMilliseconds < 3000L)
