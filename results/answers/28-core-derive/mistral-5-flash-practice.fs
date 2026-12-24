module Solution

open Given

let private integerPower n exponent =
    let rec loop acc b e =
        if e = 0 then acc
        elif e % 2 = 1 then loop (acc * b) (b * b) (e / 2)
        else loop acc (b * b) (e / 2)
    loop 1 n exponent

let rec simplify expression =
    match expression with
    | Number _
    | Variable _ -> expression
    | Sum (a, b) ->
        let a' = simplify a
        let b' = simplify b
        match a', b' with
        | Number x, Number y -> Number (x + y)
        | Number 0, _ -> b'
        | _, Number 0 -> a'
        | _ -> Sum (a', b')
    | Difference (a, b) ->
        let a' = simplify a
        let b' = simplify b
        match a', b' with
        | Number x, Number y -> Number (x - y)
        | _, Number 0 -> a'
        | _ when a' = b' -> Number 0
        | _ -> Difference (a', b')
    | Product (a, b) ->
        let a' = simplify a
        let b' = simplify b
        match a', b' with
        | Number x, Number y -> Number (x * y)
        | Number 0, _
        | _, Number 0 -> Number 0
        | Number 1, _ -> b'
        | _, Number 1 -> a'
        | _ -> Product (a', b')
    | Power (a, exponent) ->
        let a' = simplify a
        match a', exponent with
        | _, 0 -> Number 1
        | _, 1 -> a'
        | Number n, _ -> Number (integerPower n exponent)
        | _ -> Power (a', exponent)

let derive variable expression =
    let rec derivative expression =
        match expression with
        | Number _ -> Number 0
        | Variable name ->
            if name = variable then Number 1 else Number 0
        | Sum (a, b) ->
            Sum (derivative a, derivative b)
        | Difference (a, b) ->
            Difference (derivative a, derivative b)
        | Product (a, b) ->
            Sum (Product (derivative a, b), Product (a, derivative b))
        | Power (a, exponent) ->
            if exponent = 0 then Number 0
            else
                Product (
                    Product (Number exponent, Power (a, exponent - 1)),
                    derivative a)
    simplify (derivative expression)

let format expression =
    let precedence expression =
        match expression with
        | Sum _
        | Difference _ -> 1
        | Product _ -> 2
        | Number _
        | Variable _
        | Power _ -> 3

    let rec loop parentPrecedence rightOperand expression =
        let text =
            match expression with
            | Number n ->
                if n < 0 then "(" + string n + ")" else string n
            | Variable name -> name
            | Sum (a, b) ->
                loop 1 false a + " + " + loop 1 true b
            | Difference (a, b) ->
                loop 1 false a + " - " + loop 1 true b
            | Product (a, b) ->
                loop 2 false a + " * " + loop 2 true b
            | Power (a, exponent) ->
                let baseText =
                    match a with
                    | Power _ -> "(" + loop 0 false a + ")"
                    | _ -> loop 3 false a
                baseText + "^" + string exponent

        let ownPrecedence = precedence expression
        if ownPrecedence < parentPrecedence
           || (ownPrecedence = parentPrecedence && rightOperand) then
            "(" + text + ")"
        else
            text

    loop 0 false expression
