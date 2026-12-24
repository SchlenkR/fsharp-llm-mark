module Solution

open Given

let rec simplify (e: Expression) : Expression =
    match e with
    | Number _ | Variable _ -> e
    | Sum (a, b) ->
        let sa = simplify a
        let sb = simplify b
        match sa, sb with
        | Number x, Number y -> Number (x + y)
        | _, Number 0 -> sa
        | Number 0, _ -> sb
        | _ -> Sum (sa, sb)
    | Difference (a, b) ->
        let sa = simplify a
        let sb = simplify b
        match sa, sb with
        | Number x, Number y -> Number (x - y)
        | _, Number 0 -> sa
        | _ when sa = sb -> Number 0
        | _ -> Difference (sa, sb)
    | Product (a, b) ->
        let sa = simplify a
        let sb = simplify b
        match sa, sb with
        | Number x, Number y -> Number (x * y)
        | Number 0, _ | _, Number 0 -> Number 0
        | Number 1, _ -> sb
        | _, Number 1 -> sa
        | _ -> Product (sa, sb)
    | Power (a, n) ->
        if n = 0 then Number 1
        elif n = 1 then simplify a
        else
            let sa = simplify a
            match sa with
            | Number x ->
                let rec pow (base: int) (exp: int) (acc: int) : int =
                    if exp = 0 then acc else pow base (exp - 1) (acc * base)
                Number (pow x n 1)
            | _ -> Power (sa, n)

let derive (name: string) (e: Expression) : Expression =
    let rec deriv (e: Expression) : Expression =
        match e with
        | Number _ -> Number 0
        | Variable v -> if v = name then Number 1 else Number 0
        | Sum (a, b) -> Sum (deriv a, deriv b)
        | Difference (a, b) -> Difference (deriv a, deriv b)
        | Product (a, b) -> Sum (Product (deriv a, b), Product (a, deriv b))
        | Power (a, n) ->
            if n = 0 then Number 0
            else
                Product (Product (Number n, Power (a, n - 1)), deriv a)
    simplify (deriv e)

let format (e: Expression) : string =
    let prec (e: Expression) : int =
        match e with
        | Number _ | Variable _ -> 4
        | Power _ -> 3
        | Product _ -> 2
        | Sum _ | Difference _ -> 1
    let rec fmt (e: Expression) : string =
        match e with
        | Number n -> if n < 0 then "(" + string n + ")" else string n
        | Variable v -> v
        | Sum (a, b) ->
            let left = if prec a < 1 then "(" + fmt a + ")" else fmt a
            let right = if prec b <= 1 then "(" + fmt b + ")" else fmt b
            left + " + " + right
        | Difference (a, b) ->
            let left = if prec a < 1 then "(" + fmt a + ")" else fmt a
            let right = if prec b <= 1 then "(" + fmt b + ")" else fmt b
            left + " - " + right
        | Product (a, b) ->
            let left = if prec a < 2 then "(" + fmt a + ")" else fmt a
            let right = if prec b <= 2 then "(" + fmt b + ")" else fmt b
            left + " * " + right
        | Power (a, n) ->
            let baseStr =
                match a with
                | Power _ -> "(" + fmt a + ")"
                | _ -> if prec a < 3 then "(" + fmt a + ")" else fmt a
            baseStr + "^" + string n
    fmt e
