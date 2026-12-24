module Contract

open Solution

type Product = { Code: string; Price: decimal }
type Order = { Number: int; Item: string; Count: int }
type Customer = { Order: int; Name: string }

let cheap (products: Product list) : Product list =
    table {
        for product in products do
        where (product.Price < 10m)
        sortBy product.Price
        take 3
    }

let large (limit: decimal) (orders: Order list) (products: Product array) (customers: seq<Customer>) : (string * decimal) list =
    table {
        for order in orders do
        where (order.Count > 0)
        join product in products on (order.Item = product.Code)
        where (product.Price * decimal order.Count > limit)
        join customer in customers on (order.Number = customer.Order)
        sortBy customer.Name
        select (customer.Name, product.Price * decimal order.Count)
    }

let byItem (orders: Order list) : (string * Order list) list =
    table {
        for order in orders do
        groupBy order.Item
    }
