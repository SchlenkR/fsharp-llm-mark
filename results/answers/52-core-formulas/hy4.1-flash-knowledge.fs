module Solution

open Given

let private intPow (a: int) (n: int) : int =
    if n < 0 then
        invalidArg "exponent" "Exponent must not be negative"
    else
        let rec loop baseValue exp accumulator =
            if exp = 0 then
                accumulator
            else
                let accumulator' =
                    if exp % 2 = 1 then accumulator * baseValue
                    else accumulator

                let exp' = exp / 2
                if exp' = 0 then accumulator'
                else loop (baseValue * baseValue) exp' accumulator'

        loop a n 1

let rec simplify (expr: Expression) : Expression =
    match expr with
    | Number n -> Number n
    | Variable v -> Variable v
    | Power (_, 0) -> Number 1
    | Sum (Number 0, b) -> simplify b
    | Sum (a, Number 0) -> simplify a
    | Difference (a, Number 0) -> simplify a
    | Product (Number 0, _) -> Number 0
    | Product (_, Number 0) -> Number 0
    | Product (Number 1, b) -> simplify b
    | Product (a, Number 1) -> simplify a
    | Sum (a, b) ->
        let a' = simplify a
        let b' = simplify b
        match a', b' with
        | Number x, Number y -> Number (x + y)
        | _, Number 0 -> a'
        | Number 0, _ -> b'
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
        | Number 0, _ -> Number 0
        | _, Number 0 -> Number 0
        | Number 1, _ -> b'
        | _, Number 1 -> a'
        | _ -> Product (a', b')
    | Power (baseExpr, exponent) ->
        let base' = simplify baseExpr
        if exponent = 1 then base'
        else
            match base' with
            | Number n -> Number (intPow n exponent)
            | _ -> Power (base', exponent)

let rec private deriveRaw (variable: string) (expr: Expression) : Expression =
    match expr with
    | Number _ -> Number 0
    | Variable name -> if name = variable then Number 1 else Number 0
    | Sum (a, b) -> Sum (deriveRaw variable a, deriveRaw variable b)
    | Difference (a, b) -> Difference (deriveRaw variable a, deriveRaw variable b)
    | Product (a, b) ->
        Sum (
            Product (deriveRaw variable a, b),
            Product (a, deriveRaw variable b)
        )
    | Power (a, exponent) ->
        if exponent = 0 then Number 0
        elif exponent = 1 then deriveRaw variable a
        else
            Product (
                Product (Number exponent, Power (a, exponent - 1)),
                deriveRaw variable a
            )

let derive (variable: string) (expr: Expression) : Expression =
    simplify (deriveRaw variable expr)

let private precedence (expr: Expression) : int =
    match expr with
    | Number _ | Variable _ -> 4
    | Power _ -> 3
    | Product _ -> 2
    | Sum _ | Difference _ -> 1

let rec format (expr: Expression) : string =
    let render parentStrength isRight child =
        match child with
        | Number n when n < 0 -> "(" + string n + ")"
        | _ ->
            let childText = format child
            let childStrength = precedence child
            let needsByStrength =
                if isRight then childStrength <= parentStrength
                else childStrength < parentStrength
            let needsByPowerBase =
                parentStrength = 3 && not isRight &&
                (match child with
                 | Power _ -> true
                 | _ -> false)

            if needsByStrength || needsByPowerBase then
                "(" + childText + ")"
            else
                childText

    match expr with
    | Number n -> if n < 0 then "(" + string n + ")" else string n
    | Variable name -> name
    | Sum (a, b) -> (render 1 false a) + " + " + (render 1 true b)
    | Difference (a, b) -> (render 1 false a) + " - " + (render 1 true b)
    | Product (a, b) -> (render 2 false a) + " * " + (render 2 true b)
    | Power (a, exponent) -> (render 3 false a) + "^" + string exponent
