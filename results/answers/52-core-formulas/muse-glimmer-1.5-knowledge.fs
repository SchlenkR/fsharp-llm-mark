module Solution

open Given

let private intPow (baseValue: int) (exp: int) : int =
    if exp = 0 then
        1
    elif baseValue = 0 then
        0
    elif baseValue = 1 then
        1
    elif baseValue = -1 then
        if exp % 2 = 0 then 1 else -1
    else
        let rec loop (acc: int) (remaining: int) : int =
            if remaining = 0 then acc
            else loop (acc * baseValue) (remaining - 1)
        loop 1 exp

let rec simplify (expr: Expression) : Expression =
    match expr with
    | Number _ -> expr
    | Variable _ -> expr
    | Sum (a, b) ->
        let a' = simplify a
        let b' = simplify b
        match a', b' with
        | Number x, Number y -> Number (x + y)
        | Number 0, _ -> b'
        | _, Number 0 -> a'
        | _, _ -> Sum (a', b')
    | Difference (a, b) ->
        let a' = simplify a
        let b' = simplify b
        match a', b' with
        | Number x, Number y -> Number (x - y)
        | _, Number 0 -> a'
        | _, _ when a' = b' -> Number 0
        | _, _ -> Difference (a', b')
    | Product (a, b) ->
        let a' = simplify a
        let b' = simplify b
        match a', b' with
        | Number x, Number y -> Number (x * y)
        | Number 0, _ -> Number 0
        | _, Number 0 -> Number 0
        | Number 1, _ -> b'
        | _, Number 1 -> a'
        | _, _ -> Product (a', b')
    | Power (a, n) ->
        let a' = simplify a
        match a', n with
        | _, 0 -> Number 1
        | _, 1 -> a'
        | Number x, _ -> Number (intPow x n)
        | _, _ -> Power (a', n)

let derive (name: string) (expr: Expression) : Expression =
    let rec deriv (e: Expression) : Expression =
        match e with
        | Number _ -> Number 0
        | Variable v -> if v = name then Number 1 else Number 0
        | Sum (a, b) -> Sum (deriv a, deriv b)
        | Difference (a, b) -> Difference (deriv a, deriv b)
        | Product (a, b) -> Sum (Product (deriv a, b), Product (a, deriv b))
        | Power (a, n) ->
            if n = 0 then
                Number 0
            elif n = 1 then
                deriv a
            else
                Product (Number n, Product (Power (a, n - 1), deriv a))
    simplify (deriv expr)

let format (expr: Expression) : string =
    let rec fmt (e: Expression) : string =
        match e with
        | Number n -> if n < 0 then "(" + string n + ")" else string n
        | Variable name -> name
        | Sum (a, b) ->
            let right =
                match b with
                | Sum _ | Difference _ -> "(" + fmt b + ")"
                | _ -> fmt b
            fmt a + " + " + right
        | Difference (a, b) ->
            let right =
                match b with
                | Sum _ | Difference _ -> "(" + fmt b + ")"
                | _ -> fmt b
            fmt a + " - " + right
        | Product (a, b) ->
            let left =
                match a with
                | Sum _ | Difference _ -> "(" + fmt a + ")"
                | _ -> fmt a
            let right =
                match b with
                | Sum _ | Difference _ | Product _ -> "(" + fmt b + ")"
                | _ -> fmt b
            left + " * " + right
        | Power (baseExpr, n) ->
            let baseStr =
                match baseExpr with
                | Sum _ | Difference _ | Product _ | Power _ -> "(" + fmt baseExpr + ")"
                | _ -> fmt baseExpr
            baseStr + "^" + string n
    fmt expr
