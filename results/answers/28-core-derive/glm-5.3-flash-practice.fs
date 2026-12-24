module Solution

open Given

let rec simplifyStep e =
    match e with
    | Number n -> Number n
    | Variable v -> Variable v
    | Sum (a, b) ->
        let a, b = simplifyStep a, simplifyStep b
        match a, b with
        | Number x, Number y -> Number (x + y)
        | Number 0, _ -> b
        | _, Number 0 -> a
        | _ -> Sum (a, b)
    | Difference (a, b) ->
        let a, b = simplifyStep a, simplifyStep b
        match a, b with
        | Number x, Number y -> Number (x - y)
        | _, Number 0 -> a
        | _ when a = b -> Number 0
        | _ -> Difference (a, b)
    | Product (a, b) ->
        let a, b = simplifyStep a, simplifyStep b
        match a, b with
        | Number x, Number y -> Number (x * y)
        | Number 0, _ | _, Number 0 -> Number 0
        | Number 1, _ -> b
        | _, Number 1 -> a
        | _ -> Product (a, b)
    | Power (a, n) ->
        let a = simplifyStep a
        match a, n with
        | Number x, n -> Number (pown x n)
        | _, 0 -> Number 1
        | _, 1 -> a
        | _ -> Power (a, n)

let rec simplify e =
    let s = simplifyStep e
    if s = e then s else simplify s

let rec derive v e =
    let d = derive v
    match e with
    | Number _ -> Number 0
    | Variable w -> if w = v then Number 1 else Number 0
    | Sum (a, b) -> Sum (d a, d b)
    | Difference (a, b) -> Difference (d a, d b)
    | Product (a, b) -> Sum (Product (d a, b), Product (a, d b))
    | Power (a, n) ->
        if n = 0 then Number 0
        else Product (Product (Number n, Power (a, n - 1)), d a)
    |> simplify

let prec = function
    | Sum _ | Difference _ -> 1
    | Product _ -> 2
    | Power _ -> 3
    | Number _ | Variable _ -> 4

let rec format e =
    match e with
    | Number n -> if n < 0 then "(" + string n + ")" else string n
    | Variable v -> v
    | Sum (a, b) -> fmt 1 false a + " + " + fmt 1 true b
    | Difference (a, b) -> fmt 1 false a + " - " + fmt 1 true b
    | Product (a, b) -> fmt 2 false a + " * " + fmt 2 true b
    | Power (a, n) -> fmt 3 false a + "^" + string n

and fmt p isRight child =
    let s = format child
    let isPower = match child with Power _ -> true | _ -> false
    let needs =
        prec child < p
        || (isRight && prec child = p)
        || (p = 3 && isPower)
    if needs then "(" + s + ")" else s
