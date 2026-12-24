module Solution

open Given

let private powInt (b: int) (e: int) =
    let mutable result = 1
    let mutable i = 0
    while i < e do
        result <- result * b
        i <- i + 1
    result

let rec simplify (expr: Expression) : Expression =
    match expr with
    | Number n -> Number n
    | Variable v -> Variable v
    | Sum (aExpr, bExpr) ->
        let a = simplify aExpr
        let b = simplify bExpr
        match a, b with
        | Number 0, _ -> b
        | _, Number 0 -> a
        | Number x, Number y -> Number (x + y)
        | _ -> Sum (a, b)
    | Difference (aExpr, bExpr) ->
        let a = simplify aExpr
        let b = simplify bExpr
        match a, b with
        | _, Number 0 -> a
        | Number x, Number y -> Number (x - y)
        | _ when a = b -> Number 0
        | _ -> Difference (a, b)
    | Product (aExpr, bExpr) ->
        let a = simplify aExpr
        let b = simplify bExpr
        match a, b with
        | Number 0, _ | _, Number 0 -> Number 0
        | Number 1, _ -> b
        | _, Number 1 -> a
        | Number x, Number y -> Number (x * y)
        | _ -> Product (a, b)
    | Power (bExpr, e) ->
        if e = 0 then Number 1
        elif e = 1 then simplify bExpr
        else
            let b = simplify bExpr
            match b with
            | Number n -> Number (powInt n e)
            | _ -> Power (b, e)

let derive (name: string) (expr: Expression) : Expression =
    let rec deriv (e: Expression) : Expression =
        match e with
        | Number _ -> Number 0
        | Variable v -> if v = name then Number 1 else Number 0
        | Sum (a, b) -> Sum (deriv a, deriv b)
        | Difference (a, b) -> Difference (deriv a, deriv b)
        | Product (a, b) ->
            Sum (Product (deriv a, b), Product (a, deriv b))
        | Power (a, n) ->
            if n = 0 then Number 0
            else Product (Product (Number n, Power (a, n - 1)), deriv a)
    simplify (deriv expr)

let format (expr: Expression) : string =
    let rec precedence (e: Expression) : int =
        match e with
        | Sum _ | Difference _ -> 1
        | Product _ -> 2
        | Power _ -> 3
        | Number _ | Variable _ -> 4

    let rec fmt (e: Expression) : string =
        match e with
        | Number n ->
            if n < 0 then "(" + string n + ")" else string n
        | Variable v -> v
        | Sum (a, b) ->
            let sa = fmt a
            let sb = fmt b
            let sb' = if precedence b <= 1 then "(" + sb + ")" else sb
            sa + " + " + sb'
        | Difference (a, b) ->
            let sa = fmt a
            let sb = fmt b
            let sb' = if precedence b <= 1 then "(" + sb + ")" else sb
            sa + " - " + sb'
        | Product (a, b) ->
            let sa = fmt a
            let sb = fmt b
            let sa' = if precedence a < 2 then "(" + sa + ")" else sa
            let sb' = if precedence b <= 2 then "(" + sb + ")" else sb
            sa' + " * " + sb'
        | Power (a, n) ->
            let sa = fmt a
            let sa' = if precedence a <= 3 then "(" + sa + ")" else sa
            sa' + "^" + string n

    fmt expr
