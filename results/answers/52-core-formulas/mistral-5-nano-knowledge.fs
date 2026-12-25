module Solution

open Given

type private FormatContext =
    | Top
    | AddLeft
    | AddRight
    | ProductLeft
    | ProductRight
    | PowerBase

let simplify (expression: Expression) : Expression =
    let rec integerPower (baseValue: int) (exponent: int) : int =
        if exponent = 0 then
            1
        else
            let half = integerPower baseValue (exponent / 2)
            let squared = half * half
            if exponent % 2 = 0 then
                squared
            else
                squared * baseValue

    let rec loop (expr: Expression) : Expression =
        match expr with
        | Number _ -> expr
        | Variable _ -> expr
        | Sum (left, right) ->
            let left' = loop left
            let right' = loop right
            match left', right' with
            | Number a, Number b -> Number (a + b)
            | Number 0, v -> v
            | v, Number 0 -> v
            | _ -> Sum (left', right')
        | Difference (left, right) ->
            let left' = loop left
            let right' = loop right
            match left', right' with
            | Number a, Number b -> Number (a - b)
            | _ when left' = right' -> Number 0
            | v, Number 0 -> v
            | _ -> Difference (left', right')
        | Product (left, right) ->
            let left' = loop left
            let right' = loop right
            match left', right' with
            | Number a, Number b -> Number (a * b)
            | Number 0, _ -> Number 0
            | _, Number 0 -> Number 0
            | Number 1, v -> v
            | v, Number 1 -> v
            | _ -> Product (left', right')
        | Power (baseExpr, exponent) ->
            if exponent = 0 then
                Number 1
            else
                let simplifiedBase = loop baseExpr
                if exponent = 1 then
                    simplifiedBase
                else
                    match simplifiedBase with
                    | Number n when exponent > 1 -> Number (integerPower n exponent)
                    | _ -> Power (simplifiedBase, exponent)

    loop expression

let derive (target: string) (expression: Expression) : Expression =
    let rec loop (expr: Expression) : Expression =
        match expr with
        | Number _ -> Number 0
        | Variable name ->
            if name = target then Number 1 else Number 0
        | Sum (left, right) ->
            Sum (loop left, loop right)
        | Difference (left, right) ->
            Difference (loop left, loop right)
        | Product (left, right) ->
            let left' = loop left
            let right' = loop right
            Sum (Product (left', right), Product (left, right'))
        | Power (baseExpr, exponent) ->
            if exponent = 0 then
                Number 0
            elif exponent = 1 then
                loop baseExpr
            else
                let baseDerivative = loop baseExpr
                Product (Product (Number exponent, Power (baseExpr, exponent - 1)), baseDerivative)

    simplify (loop expression)

let format (expression: Expression) : string =
    let rec loop (context: FormatContext) (expr: Expression) : string =
        match expr with
        | Number n ->
            if n < 0 then sprintf "(%d)" n else sprintf "%d" n
        | Variable name -> name
        | Sum (left, right) ->
            let body = (loop AddLeft left) + " + " + (loop AddRight right)
            match context with
            | AddRight | ProductLeft | ProductRight | PowerBase -> "(" + body + ")"
            | _ -> body
        | Difference (left, right) ->
            let body = (loop AddLeft left) + " - " + (loop AddRight right)
            match context with
            | AddRight | ProductLeft | ProductRight | PowerBase -> "(" + body + ")"
            | _ -> body
        | Product (left, right) ->
            let body = (loop ProductLeft left) + " * " + (loop ProductRight right)
            match context with
            | ProductRight | PowerBase -> "(" + body + ")"
            | _ -> body
        | Power (baseExpr, exponent) ->
            let exponentText =
                if exponent < 0 then sprintf "(%d)" exponent else sprintf "%d" exponent
            let body = (loop PowerBase baseExpr) + "^" + exponentText
            match context with
            | PowerBase -> "(" + body + ")"
            | _ -> body

    loop Top expression
