module Solution

open Given

let private intPower baseValue exponent =
    let rec loop baseValue exponent =
        if exponent = 0 then 1
        else
            let half = loop baseValue (exponent / 2)
            let square = half * half
            if exponent % 2 = 0 then square else square * baseValue
    loop baseValue exponent

let rec private simplifyExpr expr =
    match expr with
    | Number _
    | Variable _ -> expr
    | Sum(left, right) ->
        let left = simplifyExpr left
        let right = simplifyExpr right
        match left, right with
        | Number a, Number b -> Number (a + b)
        | Number 0, _ -> right
        | _, Number 0 -> left
        | _ -> Sum(left, right)
    | Difference(left, right) ->
        let left = simplifyExpr left
        let right = simplifyExpr right
        match left, right with
        | Number a, Number b -> Number (a - b)
        | _, Number 0 -> left
        | _ when left = right -> Number 0
        | _ -> Difference(left, right)
    | Product(left, right) ->
        let left = simplifyExpr left
        let right = simplifyExpr right
        match left, right with
        | Number a, Number b -> Number (a * b)
        | Number 0, _
        | _, Number 0 -> Number 0
        | Number 1, _ -> right
        | _, Number 1 -> left
        | _ -> Product(left, right)
    | Power(baseExpr, exponent) ->
        let baseExpr = simplifyExpr baseExpr
        if exponent = 0 then Number 1
        elif exponent = 1 then baseExpr
        elif exponent < 0 then Power(baseExpr, exponent)
        else
            match baseExpr with
            | Number n -> Number (intPower n exponent)
            | _ -> Power(baseExpr, exponent)

let simplify expr =
    simplifyExpr expr

let rec private deriveRaw name expr =
    match expr with
    | Number _ -> Number 0
    | Variable variable ->
        if variable = name then Number 1 else Number 0
    | Sum(left, right) ->
        Sum(deriveRaw name left, deriveRaw name right)
    | Difference(left, right) ->
        Difference(deriveRaw name left, deriveRaw name right)
    | Product(left, right) ->
        Sum(
            Product(deriveRaw name left, right),
            Product(left, deriveRaw name right)
        )
    | Power(baseExpr, exponent) ->
        if exponent = 0 then Number 0
        elif exponent = 1 then deriveRaw name baseExpr
        else
            Product(
                Number exponent,
                Product(Power(baseExpr, exponent - 1), deriveRaw name baseExpr)
            )

let derive name expr =
    simplifyExpr (deriveRaw name expr)

let private precedence expr =
    match expr with
    | Sum _
    | Difference _ -> 1
    | Product _ -> 2
    | Power _ -> 3
    | Number _
    | Variable _ -> 4

let rec private formatExpr expr =
    let child parentPrecedence isRight childExpr =
        let text = formatExpr childExpr
        let childPrecedence = precedence childExpr
        if childPrecedence < parentPrecedence
           || (isRight && childPrecedence = parentPrecedence) then
            "(" + text + ")"
        else
            text

    match expr with
    | Number number ->
        if number < 0 then "(" + string number + ")" else string number
    | Variable name -> name
    | Sum(left, right) ->
        let leftText = child 1 false left
        let rightText = child 1 true right
        leftText + " + " + rightText
    | Difference(left, right) ->
        let leftText = child 1 false left
        let rightText = child 1 true right
        leftText + " - " + rightText
    | Product(left, right) ->
        let leftText = child 2 false left
        let rightText = child 2 true right
        leftText + " * " + rightText
    | Power(baseExpr, exponent) ->
        let baseText = formatExpr baseExpr
        let needsParentheses =
            match baseExpr with
            | Power _ -> true
            | _ -> precedence baseExpr < 3
        let baseText =
            if needsParentheses then "(" + baseText + ")" else baseText
        baseText + "^" + string exponent

let format expr =
    formatExpr expr
