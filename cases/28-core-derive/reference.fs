module Solution

open Given

let private power number exponent = Seq.replicate exponent number |> Seq.fold (*) 1

let private reduce expression =
    match expression with
    | Sum (Number a, Number b) -> Number (a + b)
    | Difference (Number a, Number b) -> Number (a - b)
    | Product (Number a, Number b) -> Number (a * b)
    | Power (Number a, exponent) -> Number (power a exponent)
    | Sum (it, Number 0)
    | Sum (Number 0, it)
    | Difference (it, Number 0)
    | Product (it, Number 1)
    | Product (Number 1, it)
    | Power (it, 1) -> it
    | Product (_, Number 0)
    | Product (Number 0, _) -> Number 0
    | Difference (a, b) when a = b -> Number 0
    | Power (_, 0) -> Number 1
    | _ -> expression

let rec simplify expression =
    match expression with
    | Number _
    | Variable _ -> expression
    | Sum (a, b) -> reduce (Sum (simplify a, simplify b))
    | Difference (a, b) -> reduce (Difference (simplify a, simplify b))
    | Product (a, b) -> reduce (Product (simplify a, simplify b))
    | Power (a, exponent) -> reduce (Power (simplify a, exponent))

let derive variable expression =
    let rec slope expression =
        match expression with
        | Number _
        | Power (_, 0) -> Number 0
        | Variable name -> Number (if name = variable then 1 else 0)
        | Sum (a, b) -> Sum (slope a, slope b)
        | Difference (a, b) -> Difference (slope a, slope b)
        | Product (a, b) -> Sum (Product (slope a, b), Product (a, slope b))
        | Power (a, exponent) -> Product (Product (Number exponent, Power (a, exponent - 1)), slope a)

    expression |> slope |> simplify

let private strength expression =
    match expression with
    | Sum _
    | Difference _ -> 1
    | Product _ -> 2
    | Power _ -> 3
    | Number _
    | Variable _ -> 4

let rec format expression =
    let atLeast needed operand =
        if strength operand < needed then $"({format operand})" else format operand

    match expression with
    | Number value when value < 0 -> $"({value})"
    | Number value -> string value
    | Variable name -> name
    | Sum (a, b) -> $"{atLeast 1 a} + {atLeast 2 b}"
    | Difference (a, b) -> $"{atLeast 1 a} - {atLeast 2 b}"
    | Product (a, b) -> $"{atLeast 2 a} * {atLeast 3 b}"
    | Power (a, exponent) -> $"{atLeast 4 a}^{exponent}"
