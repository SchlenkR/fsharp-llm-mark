module Solution

open Given

let rec simplify (e: Expression) : Expression =
    match e with
    | Number _ | Variable _ -> e
    | Sum (a, b) ->
        let a, b = simplify a, simplify b
        match a, b with
        | Number m, Number n -> Number (m + n)
        | _, Number 0 -> a
        | Number 0, _ -> b
        | _ -> Sum (a, b)
    | Difference (a, b) ->
        let a, b = simplify a, simplify b
        match a, b with
        | Number m, Number n -> Number (m - n)
        | _, Number 0 -> a
        | _ when a = b -> Number 0
        | _ -> Difference (a, b)
    | Product (a, b) ->
        let a, b = simplify a, simplify b
        match a, b with
        | Number m, Number n -> Number (m * n)
        | Number 0, _ | _, Number 0 -> Number 0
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
            | Number m -> Number (pown m n)
            | _ -> Power (a, n)

let rec rawDerive (v: string) (e: Expression) : Expression =
    match e with
    | Number _ -> Number 0
    | Variable w -> if w = v then Number 1 else Number 0
    | Sum (a, b) -> Sum (rawDerive v a, rawDerive v b)
    | Difference (a, b) -> Difference (rawDerive v a, rawDerive v b)
    | Product (a, b) -> Sum (Product (rawDerive v a, b), Product (a, rawDerive v b))
    | Power (a, n) ->
        if n = 0 then Number 0
        else Product (Product (Number n, Power (a, n - 1)), rawDerive v a)

let derive (v: string) (e: Expression) : Expression =
    simplify (rawDerive v e)

let rec format (e: Expression) : string =
    match e with
    | Number n -> if n < 0 then "(" + string n + ")" else string n
    | Variable v -> v
    | Power (b, n) ->
        let bt =
            match b with
            | Sum _ | Difference _ | Product _ | Power _ -> "(" + format b + ")"
            | _ -> format b
        bt + "^" + string n
    | Sum (a, b) ->
        let rt =
            match b with
            | Sum _ | Difference _ -> "(" + format b + ")"
            | _ -> format b
        format a + " + " + rt
    | Difference (a, b) ->
        let rt =
            match b with
            | Sum _ | Difference _ -> "(" + format b + ")"
            | _ -> format b
        format a + " - " + rt
    | Product (a, b) ->
        let lt =
            match a with
            | Sum _ | Difference _ -> "(" + format a + ")"
            | _ -> format a
        let rt =
            match b with
            | Sum _ | Difference _ | Product _ -> "(" + format b + ")"
            | _ -> format b
        lt + " * " + rt
