module Contract

open Solution

type Customer = { Id: int; Name: string }
type Product = { Code: string; Price: decimal }
type Order = { Number: int; CustomerId: int; Product: string; Count: int }

let recentBulk (orders: Order list) : Order list =
    table {
        for order in orders do
        sortBy (-order.Number)
        take 3
        where (order.Count >= 10)
    }

let largest (minimum: decimal) (products: seq<Product>) (orders: Order array) : (Product * Order) list =
    table {
        for product in products do
        join order in orders on (product.Code = order.Product)
        where (product.Price * decimal order.Count >= minimum)
        sortBy (-product.Price * decimal order.Count)
        take 3
    }

let orderNumbers (customers: seq<Customer>) (orders: seq<Order>) : (string * int option) list =
    table {
        for customer in customers do
        leftJoin order in orders on (customer.Id = order.CustomerId)
        select (customer.Name, order |> Option.map _.Number)
    }

let invoiceLines (orders: Order list) (customers: Customer list) (products: seq<Product>) : (int * string option * decimal) list =
    table {
        for order in orders do
        where (order.Count > 0)
        leftJoin customer in customers on (order.CustomerId = customer.Id)
        join product in products on (order.Product = product.Code)
        sortBy (customer |> Option.map _.Name)
        select (order.Number, customer |> Option.map _.Name, product.Price * decimal order.Count)
    }
