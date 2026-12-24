module Solution

open Given

let rec simplify expression =
    match expression with
    | Number _
    | Variable _ ->
        expression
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

        match baseExpression, exponent with
        | _, 0 -> Number 1
        | _, 1 -> baseExpression
        | Number value, _ -> Number (pown value exponent)
        | _ -> Power (baseExpression, exponent)

let rec derive variable expression =
    let derivative =
        match expression with
        | Number _ -> Number 0
        | Variable name ->
            if name = variable then Number 1 else Number 0
        | Sum (left, right) ->
            Sum (derive variable left, derive variable right)
        | Difference (left, right) ->
            Difference (derive variable left, derive variable right)
        | Product (left, right) ->
            Sum (
                Product (derive variable left, right),
                Product (left, derive variable right)
            )
        | Power (_, 0) ->
            Number 0
        | Power (baseExpression, exponent) ->
            Product (
                Product (
                    Number exponent,
                    Power (baseExpression, exponent - 1)
                ),
                derive variable baseExpression
            )

    simplify derivative

let private parenthesize text = "(" + text + ")"

let rec format expression =
    match expression with
    | Number value when value < 0 ->
        parenthesize (string value)
    | Number value ->
        string value
    | Variable name ->
        name
    | Sum (left, right) ->
        let rightText =
            match right with
            | Sum _
            | Difference _ -> parenthesize (format right)
            | _ -> format right

        format left + " + " + rightText
    | Difference (left, right) ->
        let rightText =
            match right with
            | Sum _
            | Difference _ -> parenthesize (format right)
            | _ -> format right

        format left + " - " + rightText
    | Product (left, right) ->
        let leftText =
            match left with
            | Sum _
            | Difference _ -> parenthesize (format left)
            | _ -> format left

        let rightText =
            match right with
            | Sum _
            | Difference _
            | Product _ -> parenthesize (format right)
            | _ -> format right

        leftText + " * " + rightText
    | Power (baseExpression, exponent) ->
        let baseText =
            match baseExpression with
            | Number _
            | Variable _ -> format baseExpression
            | _ -> parenthesize (format baseExpression)

        baseText + "^" + string exponent
