module Solution

open Given

let private integerPower (value: int) (exponent: int) : int =
    let rec loop (acc: int) (factor: int) (remaining: int) : int =
        if remaining = 0 then
            acc
        elif remaining = 1 then
            acc * factor
        else
            let acc' =
                if remaining % 2 = 1 then
                    acc * factor
                else
                    acc

            loop acc' (factor * factor) (remaining / 2)

    loop 1 value exponent

let rec simplify (expression: Expression) : Expression =
    match expression with
    | Number _ | Variable _ ->
        expression
    | Power (_, 0) ->
        Number 1
    | Sum (left, Number 0) ->
        simplify left
    | Sum (Number 0, right) ->
        simplify right
    | Difference (left, Number 0) ->
        simplify left
    | Product (Number 0, _) ->
        Number 0
    | Product (_, Number 0) ->
        Number 0
    | Product (Number 1, right) ->
        simplify right
    | Product (left, Number 1) ->
        simplify left
    | Power (baseExpression, 1) ->
        simplify baseExpression
    | Sum (left, right) ->
        let left' = simplify left
        let right' = simplify right

        match left', right' with
        | Number a, Number b -> Number (a + b)
        | _, Number 0 -> left'
        | Number 0, _ -> right'
        | _ -> Sum (left', right')
    | Difference (left, right) ->
        let left' = simplify left
        let right' = simplify right

        match left', right' with
        | Number a, Number b -> Number (a - b)
        | _, Number 0 -> left'
        | _ when left' = right' -> Number 0
        | _ -> Difference (left', right')
    | Product (left, right) ->
        let left' = simplify left
        let right' = simplify right

        match left', right' with
        | Number a, Number b -> Number (a * b)
        | Number 0, _ -> Number 0
        | _, Number 0 -> Number 0
        | Number 1, _ -> right'
        | _, Number 1 -> left'
        | _ -> Product (left', right')
    | Power (baseExpression, exponent) ->
        let base' = simplify baseExpression

        match base' with
        | Number value when exponent >= 0 ->
            Number (integerPower value exponent)
        | _ ->
            Power (base', exponent)

let rec derive (variable: string) (expression: Expression) : Expression =
    match expression with
    | Number _ ->
        Number 0
    | Variable name ->
        if name = variable then Number 1 else Number 0
    | Sum (left, right) ->
        simplify (Sum (derive variable left, derive variable right))
    | Difference (left, right) ->
        simplify (Difference (derive variable left, derive variable right))
    | Product (left, right) ->
        let leftDerivative = derive variable left
        let rightDerivative = derive variable right

        let result =
            Sum (Product (leftDerivative, right), Product (left, rightDerivative))

        simplify result
    | Power (baseExpression, exponent) ->
        if exponent = 0 then
            Number 0
        else
            let baseDerivative = derive variable baseExpression

            let result =
                Product (
                    Product (Number exponent, Power (baseExpression, exponent - 1)),
                    baseDerivative
                )

            simplify result

let format (expression: Expression) : string =
    let rec show parent isRight current =
        let precedence =
            match current with
            | Sum _ | Difference _ -> 1
            | Product _ -> 2
            | Power _ -> 3
            | Number _ | Variable _ -> 4

        let text =
            match current with
            | Number value ->
                if value < 0 then
                    "(" + string value + ")"
                else
                    string value
            | Variable name ->
                name
            | Sum (left, right) ->
                show 1 false left + " + " + show 1 true right
            | Difference (left, right) ->
                show 1 false left + " - " + show 1 true right
            | Product (left, right) ->
                show 2 false left + " * " + show 2 true right
            | Power (baseExpression, exponent) ->
                let exponentText =
                    if exponent < 0 then
                        "(" + string exponent + ")"
                    else
                        string exponent

                show 3 false baseExpression + "^" + exponentText

        let parenthesize =
            match parent with
            | 1 -> precedence = 1 && isRight
            | 2 -> precedence < 2 || (precedence = 2 && isRight)
            | 3 -> precedence <= 3
            | _ -> false

        if parenthesize then
            "(" + text + ")"
        else
            text

    show 0 false expression
