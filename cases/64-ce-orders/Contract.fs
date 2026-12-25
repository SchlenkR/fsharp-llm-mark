module Contract

open Given
open Solution

type AddressForm = { Street: string; City: string }
type LineForm = { ProductCode: string; Quantity: int }
type OrderForm = { Customer: string; Address: AddressForm; Lines: LineForm list }

type Product = { Code: string; Price: decimal }
type Address = { Street: string; City: string }
type OrderLine = { Product: Product; Quantity: int }
type Order = { Customer: string; Address: Address; Lines: OrderLine list; Shipping: decimal }

type Problem =
    | Missing
    | TooSmall of least: int
    | UnknownProduct of code: string
    | NotDelivered of city: string

let private filled (text: string) : Check<string, Problem> =
    validate {
        let trimmed = text.Trim()
        do! ensure Missing (trimmed <> "")
        return trimmed
    }

let private findProduct catalogue text : Check<Product, Problem> =
    validate {
        let! code = filled text

        return!
            match Map.tryFind code catalogue with
            | Some product -> Ok product
            | None -> Error [{ Path = []; Problem = UnknownProduct code }]
    }

let private checkAddress (form: AddressForm) : Check<Address, Problem> =
    validate {
        let! street = field "street" (filled form.Street)
        and! city = field "city" (filled form.City)
        return { Street = street; City = city }
    }

let private checkLine catalogue (form: LineForm) : Check<OrderLine, Problem> =
    validate {
        let! product = field "productCode" (findProduct catalogue form.ProductCode)
        and! () = field "quantity" (ensure (TooSmall 1) (form.Quantity >= 1))
        return { Product = product; Quantity = form.Quantity }
    }

/// The carrier is asked for a price only if the order itself is valid.
let checkOrder
    (catalogue: Map<string, Product>)
    (askCarrier: Address -> OrderLine list -> Check<decimal, Problem>)
    (form: OrderForm)
    : Check<Order, Problem> =
    validate {
        let! customer = field "customer" (filled form.Customer)
        and! address = field "address" (checkAddress form.Address)
        and! lines = field "lines" (each (checkLine catalogue) form.Lines)
        do! field "lines" (ensure Missing (not lines.IsEmpty))
        let! shipping = field "address" (askCarrier address lines)
        return { Customer = customer; Address = address; Lines = lines; Shipping = shipping }
    }
