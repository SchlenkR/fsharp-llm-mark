module Solution

open Given

let rec simplify expression =
    match expression with
    | Number n -> Number n
    | Variable name -> Variable name
    | Sum (a, b) ->
        let a = simplify a
        let b = simplify b
        match a, b with
        | Number x, Number y -> Number (x + y)
        | Number 0, _ -> b
        | _, Number 0 -> a
        | _ -> Sum (a, b)
    | Difference (a, b) ->
        let a = simplify a
        let b = simplify b
        match a, b with
        | Number x, Number y -> Number (x - y)
        | _, Number 0 -> a
        | _ when a = b -> Number 0
        | _ -> Difference (a, b)
    | Product (a, b) ->
        let a = simplify a
        let b = simplify b
        match a, b with
        | Number x, Number y -> Number (x * y)
        | Number 0, _ | _, Number 0 -> Number 0
        | Number 1, _ -> b
        | _, Number 1 -> a
        | _ -> Product (a, b)
    | Power (a, exponent) ->
        match exponent with
        | 0 -> Number 1
        | 1 -> simplify a
        | _ ->
            let a = simplify a
            match a with
            | Number n -> Number (pown n exponent)
            | _ -> Power (a, exponent)

let rec derive name expression =
    let result =
        match expression with
        | Number _ -> Number 0
        | Variable variable ->
            if variable = name then Number 1 else Number 0
        | Sum (a, b) ->
            Sum (derive name a, derive name b)
        | Difference (a, b) ->
            Difference (derive name a, derive name b)
        | Product (a, b) ->
            Sum (Product (derive name a, b), Product (a, derive name b))
        | Power (a, exponent) ->
            if exponent = 0 then
                Number 0
            else
                Product (
                    Product (Number exponent, Power (a, exponent - 1)),
                    derive name a
                )
    simplify result

let private precedence expression =
    match expression with
    | Sum _ | Difference _ -> 1
    | Product _ -> 2
    | _ -> 3

let rec format expression =
    let parenthesize text = "(" + text + ")"
    let child parentPrecedence isRight expression =
        let text = format expression
        let needsParentheses =
            precedence expression < parentPrecedence ||
            (isRight && precedence expression = parentPrecedence)
        if needsParentheses then parenthesize text else text

    match expression with
    | Number n ->
        if n < 0 then parenthesize (string n) else string n
    | Variable name -> name
    | Sum (a, b) ->
        child 1 false a + " + " + child 1 true b
    | Difference (a, b) ->
        child 1 false a + " - " + child 1 true b
    | Product (a, b) ->
        child 2 false a + " * " + child 2 true b
    | Power (a, exponent) ->
        let baseText =
            let text = format a
            match a with
            | Power _ -> parenthesize text
            | _ ->
                if precedence a < 3 then parenthesize text else text
        baseText + "^" + string exponent
