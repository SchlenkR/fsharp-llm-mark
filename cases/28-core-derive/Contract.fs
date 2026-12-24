module Contract

open Given
open Solution

let formula: Expression = Difference (Product (Sum (Variable "x", Number 2), Power (Variable "y", 3)), Number 4)
let text: string = format formula
let short: Expression = simplify (Sum (Product (Number 1, Variable "x"), Number 0))
let slope: string = formula |> derive "x" |> format
