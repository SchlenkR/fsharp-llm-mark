module Contract

open Given
open Solution

type Problem =
    | Missing
    | TooSmall of least: int
    | Unknown of code: string

type ItemForm = { Code: string; Count: int }
type AddressForm = { Street: string; Zip: string }
type OrderForm = { Name: string; Express: bool; Address: AddressForm; Items: ItemForm list }

let private filled (text: string) : Result<string, Issue<Problem> list> =
    validate {
        do! ensure Missing (text <> "")
        return text.Trim()
    }

let private item (known: string list) (form: ItemForm) : Result<string * int, Issue<Problem> list> =
    validate {
        let! code =
            field "code" (validate {
                let! code = filled form.Code
                do! ensure (Unknown code) (List.contains code known)
                return code
            })
        and! () = field "count" (ensure (TooSmall 1) (form.Count >= 1))
        return code, form.Count
    }

let order (known: string list) (form: OrderForm) : Result<string * string * (string * int) list, Issue<Problem> list> =
    validate {
        let! name = field "name" (filled form.Name)
        and! street, zip =
            field "address" (validate {
                let! street = field "street" (filled form.Address.Street)
                and! zip = field "zip" (filled form.Address.Zip)
                return street, zip
            })
        and! items = field "items" (each (item known) form.Items)

        if form.Express then
            do! field "items" (ensure (TooSmall 1) (not items.IsEmpty))

        return name, $"{street}, {zip}", items
    }
