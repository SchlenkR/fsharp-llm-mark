module Solution

open Given

let rec simplify (e: Expression) : Expression =
    match e with
    | Number _ | Variable _ -> e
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
        | Number 0, _ | _, Number 0 -> Number 0
        | Number 1, _ -> b'
        | _, Number 1 -> a'
        | _ -> Product (a', b')
    | Power (a, n) ->
        let a' = simplify a
        if n = 0 then Number 1
        elif n = 1 then a'
        else
            match a' with
            | Number x ->
                let rec pow (x: int) (n: int) =
                    if n = 0 then 1 else x * pow x (n - 1)
                Number (pow x n)
            | _ -> Power (a', n)

let rec derive (name: string) (e: Expression) : Expression =
    let d = derive name
    match e with
    | Number _ -> Number 0
    | Variable v -> if v = name then Number 1 else Number 0
    | Sum (a, b) -> simplify (Sum (d a, d b))
    | Difference (a, b) -> simplify (Difference (d a, d b))
    | Product (a, b) -> simplify (Sum (Product (d a, b), Product (a, d b)))
    | Power (a, n) ->
        if n = 0 then Number 0
        elif n = 1 then d a
        else simplify (Product (Product (Number n, Power (a, n - 1)), d a))

let prec (e: Expression) =
    match e with
    | Number _ | Variable _ -> 4
    | Power _ -> 3
    | Product _ -> 2
    | Sum _ | Difference _ -> 1

let rec format (e: Expression) : string =
    let rec fmt (parentPrec: int) (isRight: bool) (e: Expression) : string =
        let s =
            match e with
            | Number n -> if n < 0 then sprintf "(%d)" n else string n
            | Variable v -> v
            | Sum (a, b) -> fmt 1 false a + " + " + fmt 1 true b
            | Difference (a, b) -> fmt 1 false a + " - " + fmt 1 true b
            | Product (a, b) -> fmt 2 false a + " * " + fmt 2 true b
            | Power (a, n) ->
                let baseStr =
                    match a with
                    | Power _ -> "(" + fmt 0 false a + ")"
                    | Number nn when nn < 0 -> fmt 0 false a
                    | _ when prec a < 3 -> "(" + fmt 0 false a + ")"
                    | _ -> fmt 0 false a
                baseStr + "^" + string n
        let p = prec e
        let needParen =
            if parentPrec = 0 then false
            elif isRight then p <= parentPrec
            else p < parentPrec
        if needParen then "(" + s + ")" else s
    fmt 0 false e
