module Solution

open Given

let rec simplify expression =
    match expression with
    | Number _
    | Variable _ -> expression
    | Sum (left, right) ->
        let left = simplify left
        let right = simplify right
        match left, right with
        | Number a, Number b -> Number (a + b)
        | Number 0, _ -> right
        | _, Number 0 -> left
        | _ -> Sum (left, right)
    | Difference (left, right) ->
        let left = simplify left
        let right = simplify right
        match left, right with
        | Number a, Number b -> Number (a - b)
        | _, Number 0 -> left
        | _ when left = right -> Number 0
        | _ -> Difference (left, right)
    | Product (left, right) ->
        let left = simplify left
        let right = simplify right
        match left, right with
        | Number a, Number b -> Number (a * b)
        | Number 0, _
        | _, Number 0 -> Number 0
        | Number 1, _ -> right
        | _, Number 1 -> left
        | _ -> Product (left, right)
    | Power (baseExpression, exponent) ->
        let baseExpression = simplify baseExpression
        if exponent = 0 then
            Number 1
        elif exponent = 1 then
            baseExpression
        else
            match baseExpression with
            | Number number -> Number (pown number exponent)
            | _ -> Power (baseExpression, exponent)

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
        simplify (
            Sum (
                Product (derive variable left, right),
                Product (left, derive variable right)))
    | Power (baseExpression, exponent) ->
        if exponent = 0 then
            Number 0
        else
            simplify (
                Product (
                    Product (Number exponent, Power (baseExpression, exponent - 1)),
                    derive variable baseExpression))

let format expression =
    let precedence expr =
        match expr with
        | Sum _ | Difference _ -> 1
        | Product _ -> 2
        | _ -> 3

    let rec render expr =
        match expr with
        | Number number ->
            let text = number.ToString(System.Globalization.CultureInfo.InvariantCulture)
            if number < 0 then "(" + text + ")" else text
        | Variable name -> name
        | Sum (left, right) -> renderBinary 1 "+" left right
        | Difference (left, right) -> renderBinary 1 "-" left right
        | Product (left, right) -> renderBinary 2 "*" left right
        | Power (baseExpression, exponent) ->
            let baseText =
                match baseExpression with
                | Number _
                | Variable _ -> render baseExpression
                | _ -> "(" + render baseExpression + ")"
            baseText + "^" + exponent.ToString(System.Globalization.CultureInfo.InvariantCulture)
    and renderBinary parentPrecedence op left right =
        let renderSide isRight side =
            let text = render side
            let sidePrecedence = precedence side
            let needsParentheses =
                sidePrecedence < parentPrecedence || (isRight && sidePrecedence = parentPrecedence)
            if needsParentheses then "(" + text + ")" else text
        renderSide false left + " " + op + " " + renderSide true right

    render expression
