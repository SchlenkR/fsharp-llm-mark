module Solution

open Given

let rec private powInt (b: int) (e: int) : int =
    if e = 0 then 1
    elif e = 1 then b
    else
        let half = powInt b (e / 2)
        let sq = half * half
        if e % 2 = 0 then sq else sq * b

let rec simplify (e: Expression) : Expression =
    match e with
    | Number n -> Number n
    | Variable v -> Variable v
    | Sum (a, b) ->
        let a = simplify a
        let b = simplify b
        match a, b with
        | Number x, Number y -> Number (x + y)
        | Number 0, _ -> b
        | _, Number 0 -> a
        | _ -> Sum (a, b)
    | Difference (a, b) ->
        let a = simplify a
        let b = simplify b
        match a, b with
        | Number x, Number y -> Number (x - y)
        | _, Number 0 -> a
        | _ when a = b -> Number 0
        | _ -> Difference (a, b)
    | Product (a, b) ->
        let a = simplify a
        let b = simplify b
        match a, b with
        | Number x, Number y -> Number (x * y)
        | Number 0, _ -> Number 0
        | _, Number 0 -> Number 0
        | Number 1, _ -> b
        | _, Number 1 -> a
        | _ -> Product (a, b)
    | Power (a, n) ->
        let a = simplify a
        match n with
        | 0 -> Number 1
        | 1 -> a
        | _ ->
            match a with
            | Number x -> Number (powInt x n)
            | _ -> Power (a, n)

let rec derive (name: string) (e: Expression) : Expression =
    match e with
    | Number _ -> Number 0
    | Variable v -> if v = name then Number 1 else Number 0
    | Sum (a, b) -> simplify (Sum (derive name a, derive name b))
    | Difference (a, b) -> simplify (Difference (derive name a, derive name b))
    | Product (a, b) ->
        simplify (Sum (Product (derive name a, b), Product (a, derive name b)))
    | Power (a, n) ->
        if n = 0 then Number 0
        elif n = 1 then derive name a
        else
            simplify (Product (Product (Number n, Power (a, n - 1)), derive name a))

let rec format (e: Expression) : string =
    match e with
    | Number n -> if n < 0 then "(" + string n + ")" else string n
    | Variable v -> v
    | Sum (a, b) ->
        let sa = format a
        let sb = format b
        let sb' =
            match b with
            | Sum _ | Difference _ -> "(" + sb + ")"
            | _ -> sb
        sa + " + " + sb'
    | Difference (a, b) ->
        let sa = format a
        let sb = format b
        let sb' =
            match b with
            | Sum _ | Difference _ -> "(" + sb + ")"
            | _ -> sb
        sa + " - " + sb'
    | Product (a, b) ->
        let sa = format a
        let sb = format b
        let sa' =
            match a with
            | Sum _ | Difference _ -> "(" + sa + ")"
            | _ -> sa
        let sb' =
            match b with
            | Sum _ | Difference _ | Product _ -> "(" + sb + ")"
            | _ -> sb
        sa' + " * " + sb'
    | Power (a, n) ->
        let sa = format a
        let sa' =
            match a with
            | Power _ | Sum _ | Difference _ | Product _ -> "(" + sa + ")"
            | _ -> sa
        sa' + "^" + string n
