module Solution

open Given

let intPow (b: int) (n: int) : int =
    let mutable result = 1
    let mutable i = 0
    while i < n do
        result <- result * b
        i <- i + 1
    result

let rec simplify (expr: Expression) : Expression =
    match expr with
    | Number n -> Number n
    | Variable v -> Variable v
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
        | Number 0, _ -> Number 0
        | _, Number 0 -> Number 0
        | Number 1, _ -> b'
        | _, Number 1 -> a'
        | _ -> Product (a', b')
    | Power (a, n) ->
        let a' = simplify a
        if n = 0 then
            Number 1
        elif n = 1 then
            a'
        else
            match a' with
            | Number x -> Number (intPow x n)
            | _ -> Power (a', n)

let rec deriveRaw (varName: string) (expr: Expression) : Expression =
    match expr with
    | Number _ -> Number 0
    | Variable v -> if v = varName then Number 1 else Number 0
    | Sum (a, b) -> Sum (deriveRaw varName a, deriveRaw varName b)
    | Difference (a, b) -> Difference (deriveRaw varName a, deriveRaw varName b)
    | Product (a, b) ->
        Sum (Product (deriveRaw varName a, b), Product (a, deriveRaw varName b))
    | Power (a, n) ->
        if n = 0 then
            Number 0
        else
            Product (Number n, Product (Power (a, n - 1), deriveRaw varName a))

let derive (varName: string) (expr: Expression) : Expression =
    simplify (deriveRaw varName expr)

let prec (expr: Expression) : int =
    match expr with
    | Number _ | Variable _ -> 4
    | Power _ -> 3
    | Product _ -> 2
    | Sum _ | Difference _ -> 1

let rec fmt (expr: Expression) : string =
    match expr with
    | Number n -> if n < 0 then "(" + string n + ")" else string n
    | Variable v -> v
    | Sum (a, b) -> fmtAddSub a false + " + " + fmtAddSub b true
    | Difference (a, b) -> fmtAddSub a false + " - " + fmtAddSub b true
    | Product (a, b) -> fmtMul a false + " * " + fmtMul b true
    | Power (a, n) -> fmtPowBase a + "^" + string n
and fmtAddSub (child: Expression) (isRight: bool) : string =
    let s = fmt child
    if isRight && prec child <= 1 then
        "(" + s + ")"
    else
        s
and fmtMul (child: Expression) (isRight: bool) : string =
    let s = fmt child
    if (isRight && prec child <= 2) || ((not isRight) && prec child < 2) then
        "(" + s + ")"
    else
        s
and fmtPowBase (child: Expression) : string =
    let s = fmt child
    match child with
    | Power _ -> "(" + s + ")"
    | _ when prec child < 3 -> "(" + s + ")"
    | _ -> s

let format (expr: Expression) : string = fmt expr
