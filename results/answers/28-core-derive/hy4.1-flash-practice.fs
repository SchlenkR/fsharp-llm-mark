module Solution

open Given

let private intPow (baseValue: int) (exponent: int) : int =
    let rec loop acc b e =
        if e = 0 then acc
        elif e = 1 then acc * b
        elif e % 2 = 0 then loop acc (b * b) (e / 2)
        else loop (acc * b) (b * b) (e / 2)
    loop 1 baseValue exponent

let rec simplify (expr: Expression) : Expression =
    match expr with
    | Number _ | Variable _ -> expr
    | Sum (a, b) ->
        match a, b with
        | Number 0, _ -> simplify b
        | _, Number 0 -> simplify a
        | _ ->
            let a' = simplify a
            let b' = simplify b
            match a', b' with
            | Number m, Number n -> Number (m + n)
            | Number 0, x -> x
            | x, Number 0 -> x
            | _ -> Sum (a', b')
    | Difference (a, b) ->
        match b with
        | Number 0 -> simplify a
        | _ ->
            let a' = simplify a
            let b' = simplify b
            match a', b' with
            | Number m, Number n -> Number (m - n)
            | x, Number 0 -> x
            | _ when a' = b' -> Number 0
            | _ -> Difference (a', b')
    | Product (a, b) ->
        match a, b with
        | Number 0, _ -> Number 0
        | _, Number 0 -> Number 0
        | Number 1, _ -> simplify b
        | _, Number 1 -> simplify a
        | _ ->
            let a' = simplify a
            let b' = simplify b
            match a', b' with
            | Number m, Number n -> Number (m * n)
            | Number 0, _ -> Number 0
            | _, Number 0 -> Number 0
            | Number 1, x -> x
            | x, Number 1 -> x
            | _ -> Product (a', b')
    | Power (a, exponent) ->
        if exponent = 0 then Number 1
        elif exponent = 1 then simplify a
        else
            match simplify a with
            | Number m -> Number (intPow m exponent)
            | a' -> Power (a', exponent)

let rec private derivative (target: string) (expr: Expression) : Expression =
    match expr with
    | Number _ -> Number 0
    | Variable name -> if name = target then Number 1 else Number 0
    | Sum (a, b) -> Sum (derivative target a, derivative target b)
    | Difference (a, b) -> Difference (derivative target a, derivative target b)
    | Product (a, b) ->
        let da = derivative target a
        let db = derivative target b
        match da, db with
        | Number 0, Number 0 -> Number 0
        | Number 0, _ -> Product (a, db)
        | _, Number 0 -> Product (da, b)
        | _ -> Sum (Product (da, b), Product (a, db))
    | Power (a, exponent) ->
        if exponent <= 0 then Number 0
        else
            let da = derivative target a
            match da with
            | Number 0 -> Number 0
            | _ when exponent = 1 -> da
            | _ -> Product (Product (Number exponent, Power (a, exponent - 1)), da)

let derive (name: string) (expr: Expression) : Expression =
    simplify (derivative name expr)

let private precedence (expr: Expression) : int =
    match expr with
    | Number _ | Variable _ -> 3
    | Power _ -> 2
    | Product _ -> 1
    | Sum _ | Difference _ -> 0

let rec format (expr: Expression) : string =
    match expr with
    | Number n when n < 0 -> "(" + string n + ")"
    | Number n -> string n
    | Variable name -> name
    | Sum (a, b) ->
        let left = format a
        let right = if precedence b <= 0 then "(" + format b + ")" else format b
        left + " + " + right
    | Difference (a, b) ->
        let left = format a
        let right = if precedence b <= 0 then "(" + format b + ")" else format b
        left + " - " + right
    | Product (a, b) ->
        let left = if precedence a < 1 then "(" + format a + ")" else format a
        let right = if precedence b <= 1 then "(" + format b + ")" else format b
        left + " * " + right
    | Power (a, exponent) ->
        let baseText =
            match a with
            | Number _ | Variable _ -> format a
            | _ -> "(" + format a + ")"
        baseText + "^" + string exponent
