module Solution

open Given

// ------------------------------------------------------------------
// simplify
// ------------------------------------------------------------------

let rec simplify (expression: Expression) : Expression =
    match expression with
    | Number value ->
        Number value
    | Variable name ->
        Variable name
    | Sum (left, right) ->
        let l = simplify left
        let r = simplify right
        match l, r with
        | Number a, Number b -> Number (a + b)
        | Number 0, _ -> r
        | _, Number 0 -> l
        | _ -> Sum (l, r)
    | Difference (left, right) ->
        let l = simplify left
        let r = simplify right
        match l, r with
        | Number a, Number b -> Number (a - b)
        | _, Number 0 -> l
        | _ when l = r -> Number 0
        | _ -> Difference (l, r)
    | Product (left, right) ->
        let l = simplify left
        let r = simplify right
        match l, r with
        | Number a, Number b -> Number (a * b)
        | Number 0, _ -> Number 0
        | _, Number 0 -> Number 0
        | Number 1, _ -> r
        | _, Number 1 -> l
        | _ -> Product (l, r)
    | Power (baseExpression, exponent) ->
        let b = simplify baseExpression
        if exponent = 0 then Number 1
        elif exponent = 1 then b
        else
            match b with
            | Number value when exponent > 1 -> Number (pown value exponent)
            | other -> Power (other, exponent)

// ------------------------------------------------------------------
// derive
// ------------------------------------------------------------------

let derive (variable: string) (expression: Expression) : Expression =
    let rec derivative expression =
        match expression with
        | Number _ ->
            Number 0
        | Variable name ->
            if name = variable then Number 1 else Number 0
        | Sum (left, right) ->
            Sum (derivative left, derivative right)
        | Difference (left, right) ->
            Difference (derivative left, derivative right)
        | Product (left, right) ->
            Sum (Product (derivative left, right), Product (left, derivative right))
        | Power (baseExpression, exponent) ->
            if exponent <= 0 then Number 0
            elif exponent = 1 then derivative baseExpression
            else
                let factor = Product (Number exponent, Power (baseExpression, exponent - 1))
                Product (factor, derivative baseExpression)
    simplify (derivative expression)

// ------------------------------------------------------------------
// format
// ------------------------------------------------------------------

// Binding strengths: ^ = 3 (tightest), * = 2, + and - = 1 (equal strength,
// read from the left), atoms = 4.

let precedenceOf (expression: Expression) : int =
    match expression with
    | Sum _ | Difference _ -> 1
    | Product _ -> 2
    | Power _ -> 3
    | Number _ | Variable _ -> 4

let exponentText (exponent: int) : string =
    if exponent < 0 then "(" + string exponent + ")" else string exponent

let rec format (expression: Expression) : string =
    match expression with
    | Number value ->
        if value < 0 then "(" + string value + ")" else string value
    | Variable name ->
        name
    | Sum (left, right) ->
        format left + " + " + asRightOperand 1 right
    | Difference (left, right) ->
        format left + " - " + asRightOperand 1 right
    | Product (left, right) ->
        asLeftOperand 2 left + " * " + asRightOperand 2 right
    | Power (baseExpression, exponent) ->
        asLeftOperand 4 baseExpression + "^" + exponentText exponent
and asLeftOperand (level: int) (expression: Expression) : string =
    if precedenceOf expression < level then "(" + format expression + ")"
    else format expression
and asRightOperand (level: int) (expression: Expression) : string =
    if precedenceOf expression <= level then "(" + format expression + ")"
    else format expression
