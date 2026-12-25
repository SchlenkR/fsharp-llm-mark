module Solution

open Given

let private integerPower baseValue exponent =
    let rec loop acc factor remaining =
        if remaining = 0 then acc
        elif remaining % 2 = 0 then
            loop acc (factor * factor) (remaining / 2)
        else
            loop (acc * factor) factor (remaining - 1)
    loop 1 baseValue exponent

let rec simplify expression =
    match expression with
    | Number _
    | Variable _ -> expression
    | Sum (left, right) ->
        let left' = simplify left
        let right' = simplify right
        match left', right' with
        | Number a, Number b -> Number (a + b)
        | Number 0, _ -> right'
        | _, Number 0 -> left'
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
        | Number 0, _
        | _, Number 0 -> Number 0
        | Number 1, _ -> right'
        | _, Number 1 -> left'
        | _ -> Product (left', right')
    | Power (baseExpression, exponent) ->
        let base' = simplify baseExpression
        match exponent with
        | 0 -> Number 1
        | 1 -> base'
        | _ ->
            match base' with
            | Number n -> Number (integerPower n exponent)
            | _ -> Power (base', exponent)

let rec derive variable expression =
    match expression with
    | Number _ -> Number 0
    | Variable name ->
        if name = variable then Number 1 else Number 0
    | Sum (left, right) ->
        simplify (Sum (derive variable left, derive variable right))
    | Difference (left, right) ->
        simplify (Difference (derive variable left, derive variable right))
    | Product (left, right) ->
        simplify
            (Sum
                (Product (derive variable left, right),
                 Product (left, derive variable right)))
    | Power (baseExpression, exponent) ->
        if exponent = 0 then Number 0
        else
            let baseDerivative = derive variable baseExpression
            if baseDerivative = Number 0 then Number 0
            else
                simplify
                    (Product
                        (Product (Number exponent, Power (baseExpression, exponent - 1)),
                         baseDerivative))

let rec format expression =
    let precedence child =
        match child with
        | Sum _
        | Difference _ -> 1
        | Product _ -> 2
        | Power _ -> 3
        | Number _
        | Variable _ -> 4

    let rec render current =
        match current with
        | Number n ->
            if n < 0 then "(" + string n + ")" else string n
        | Variable name -> name
        | Sum (left, right) -> renderBinary "+" 1 left right
        | Difference (left, right) -> renderBinary "-" 1 left right
        | Product (left, right) -> renderBinary "*" 2 left right
        | Power (baseExpression, exponent) ->
            let baseText = render baseExpression
            let needsParentheses =
                match baseExpression with
                | Power _ -> true
                | _ -> precedence baseExpression < 3
            let renderedBase =
                if needsParentheses then "(" + baseText + ")" else baseText
            renderedBase + "^" + string exponent

    and renderBinary operator parentPrecedence left right =
        let leftText = renderChild parentPrecedence false left
        let rightText = renderChild parentPrecedence true right
        leftText + " " + operator + " " + rightText

    and renderChild parentPrecedence isRight child =
        let childText = render child
        let childPrecedence = precedence child
        let needsParentheses =
            childPrecedence < parentPrecedence
            || (childPrecedence = parentPrecedence && isRight)
        if needsParentheses then "(" + childText + ")" else childText

    render expression
