module Solution

open Given
open System.Numerics

let private maxPolyTerms = 2048
let private maxCoeffPowExponent = 10000

type private Monomial = (string * bigint) list
type private Poly = Map<Monomial, bigint>

let private polyZero: Poly = Map.empty
let private polyOne: Poly = Map.ofList [ ([], 1I) ]

let private monomialMul (left: Monomial) (right: Monomial) : Monomial =
    let rec loop xs ys =
        match xs, ys with
        | [], _ -> ys
        | _, [] -> xs
        | (vx, ex) :: tx, (vy, ey) :: ty ->
            if vx = vy then
                let e = ex + ey
                if e = 0I then loop tx ty else (vx, e) :: loop tx ty
            elif compare vx vy < 0 then
                (vx, ex) :: loop tx ys
            else
                (vy, ey) :: loop xs ty
    loop left right

let private addTerm (poly: Poly) (monomial: Monomial) (coefficient: bigint) : Poly option =
    if coefficient = 0I then
        Some poly
    else
        match Map.tryFind monomial poly with
        | Some old ->
            let combined = old + coefficient
            if combined = 0I then Some (Map.remove monomial poly)
            else Some (Map.add monomial combined poly)
        | None ->
            if Map.count poly >= maxPolyTerms then None
            else Some (Map.add monomial coefficient poly)

let private polyAddOpt (left: Poly) (right: Poly) : Poly option =
    Map.toList right
    |> List.fold
        (fun accOpt (monomial, coefficient) ->
            match accOpt with
            | None -> None
            | Some acc -> addTerm acc monomial coefficient)
        (Some left)

let private polySubOpt (left: Poly) (right: Poly) : Poly option =
    Map.toList right
    |> List.fold
        (fun accOpt (monomial, coefficient) ->
            match accOpt with
            | None -> None
            | Some acc -> addTerm acc monomial (-coefficient))
        (Some left)

let private polyMulOpt (left: Poly) (right: Poly) : Poly option =
    let leftTerms = Map.toList left
    let rightTerms = Map.toList right
    leftTerms
    |> List.fold
        (fun outerOpt (m1, c1) ->
            match outerOpt with
            | None -> None
            | Some outerAcc ->
                rightTerms
                |> List.fold
                    (fun innerOpt (m2, c2) ->
                        match innerOpt with
                        | None -> None
                        | Some acc -> addTerm acc (monomialMul m1 m2) (c1 * c2))
                    (Some outerAcc))
        (Some polyZero)

let private polyPowOpt (poly: Poly) (exponent: int) : Poly option =
    if exponent < 0 then None
    elif exponent = 0 then Some polyOne
    elif exponent = 1 then Some poly
    elif Map.isEmpty poly then Some polyZero
    else
        match Map.toList poly with
        | [ (monomial, coefficient) ] ->
            if coefficient = 0I then Some polyZero
            elif coefficient <> 1I && coefficient <> (-1I) && exponent > maxCoeffPowExponent then None
            else
                let exponentBig = bigint exponent
                let resultMonomial =
                    monomial
                    |> List.map (fun (name, power) -> (name, power * exponentBig))
                    |> List.filter (fun (_, power) -> power <> 0I)
                let resultCoefficient = BigInteger.Pow(coefficient, exponent)
                if resultCoefficient = 0I then Some polyZero
                else Some (Map.ofList [ (resultMonomial, resultCoefficient) ])
        | _ ->
            let rec loop acc base e =
                if e = 0 then Some acc
                else
                    let acc' =
                        if (e &&& 1) = 1 then polyMulOpt acc base else Some acc
                    match acc' with
                    | None -> None
                    | Some a ->
                        let e' = e >>> 1
                        if e' = 0 then Some a
                        else
                            match polyMulOpt base base with
                            | None -> None
                            | Some squared -> loop a squared e'
            loop polyOne poly exponent

let private bindOpt (value: 'a option) (f: 'a -> 'b option) : 'b option =
    match value with
    | Some x -> f x
    | None -> None

let rec private polyOfExpr (expr: Expression) : Poly option =
    match expr with
    | Number 0 -> Some polyZero
    | Number value -> Some (Map.ofList [ ([], bigint value) ])
    | Variable name -> Some (Map.ofList [ ([(name, 1I)], 1I) ])
    | Sum (left, right) ->
        bindOpt (polyOfExpr left) (fun pl ->
            bindOpt (polyOfExpr right) (fun pr -> polyAddOpt pl pr))
    | Difference (left, right) ->
        bindOpt (polyOfExpr left) (fun pl ->
            bindOpt (polyOfExpr right) (fun pr -> polySubOpt pl pr))
    | Product (left, right) ->
        bindOpt (polyOfExpr left) (fun pl ->
            bindOpt (polyOfExpr right) (fun pr -> polyMulOpt pl pr))
    | Power (baseExpression, exponent) ->
        bindOpt (polyOfExpr baseExpression) (fun pb -> polyPowOpt pb exponent)

let private intFromBig (value: bigint) : int option =
    if value >= bigint (System.Int32.MinValue) && value <= bigint (System.Int32.MaxValue) then
        Some (int value)
    else
        None

let private intExponentFromBig (value: bigint) : int option =
    if value >= 1I && value <= bigint (System.Int32.MaxValue) then
        Some (int value)
    else
        None

let private monomialToExpressionOpt (monomial: Monomial) : Expression option =
    let mutable result: Expression option = None
    let mutable ok = true
    for (name, exponent) in monomial do
        if ok then
            match intExponentFromBig exponent with
            | None -> ok <- false
            | Some exponentValue ->
                let factor =
                    if exponentValue = 1 then Variable name
                    else Power (Variable name, exponentValue)
                result <-
                    match result with
                    | None -> Some factor
                    | Some accumulated -> Some (Product (accumulated, factor))
    if ok then result else None

let private termExpressionOpt (coefficient: bigint) (monomial: Monomial) : Expression option =
    match intFromBig coefficient with
    | None -> None
    | Some coefficientValue ->
        if coefficientValue = 0 then None
        elif List.isEmpty monomial then Some (Number coefficientValue)
        else
            match monomialToExpressionOpt monomial with
            | None -> None
            | Some baseExpression ->
                if coefficientValue = 1 then Some baseExpression
                else Some (Product (Number coefficientValue, baseExpression))

let private polyToExpressionOpt (poly: Poly) : Expression option =
    let terms = Map.toList poly |> List.filter (fun (_, coefficient) -> coefficient <> 0I)
    match terms with
    | [] -> Some (Number 0)
    | (firstMonomial, firstCoefficient) :: restTerms ->
        match termExpressionOpt firstCoefficient firstMonomial with
        | None -> None
        | Some initial ->
            let mutable result = initial
            let mutable ok = true
            for (monomial, coefficient) in restTerms do
                if ok then
                    let positiveCoefficient =
                        if coefficient > 0I then coefficient else -coefficient
                    match termExpressionOpt positiveCoefficient monomial with
                    | None -> ok <- false
                    | Some term ->
                        result <-
                            if coefficient > 0I then Sum (result, term)
                            else Difference (result, term)
            if ok then Some result else None

let rec private nodeCount (expr: Expression) : int =
    match expr with
    | Number _ | Variable _ -> 1
    | Sum (left, right) | Difference (left, right) | Product (left, right) ->
        1 + nodeCount left + nodeCount right
    | Power (baseExpression, _) -> 1 + nodeCount baseExpression

let private polynomialReduce (expr: Expression) : Expression =
    match expr with
    | Number _ | Variable _ -> expr
    | _ ->
        match polyOfExpr expr with
        | Some poly when Map.isEmpty poly -> Number 0
        | Some poly ->
            match polyToExpressionOpt poly with
            | Some compact when nodeCount compact < nodeCount expr -> compact
            | _ -> expr
        | None -> expr

let private intPow (value: int) (exponent: int) : int =
    if exponent < 0 then 0 else pown value exponent

let rec simplify (expr: Expression) : Expression =
    match expr with
    | Number _ | Variable _ -> expr
    | Power (_, 0) -> Number 1
    | Power (baseExpression, 1) -> simplify baseExpression
    | Power (Number value, exponent) -> Number (intPow value exponent)
    | Product (Number 0, _) | Product (_, Number 0) -> Number 0
    | Product (Number 1, rhs) -> simplify rhs
    | Product (lhs, Number 1) -> simplify lhs
    | Sum (Number 0, rhs) -> simplify rhs
    | Sum (lhs, Number 0) -> simplify lhs
    | Difference (lhs, Number 0) -> simplify lhs
    | Sum (lhs, rhs) ->
        let left = simplify lhs
        let right = simplify rhs
        match left, right with
        | Number a, Number b -> Number (a + b)
        | Number 0, _ -> right
        | _, Number 0 -> left
        | _ -> polynomialReduce (Sum (left, right))
    | Difference (lhs, rhs) ->
        let left = simplify lhs
        let right = simplify rhs
        match left, right with
        | Number a, Number b -> Number (a - b)
        | _, Number 0 -> left
        | _ when left = right -> Number 0
        | _ -> polynomialReduce (Difference (left, right))
    | Product (lhs, rhs) ->
        let left = simplify lhs
        let right = simplify rhs
        match left, right with
        | Number a, Number b -> Number (a * b)
        | Number 0, _ | _, Number 0 -> Number 0
        | Number 1, _ -> right
        | _, Number 1 -> left
        | _ -> polynomialReduce (Product (left, right))
    | Power (baseExpression, exponent) ->
        let baseSimplified = simplify baseExpression
        match baseSimplified, exponent with
        | Number value, exponentValue -> Number (intPow value exponentValue)
        | _, 0 -> Number 1
        | _, 1 -> baseSimplified
        | _ -> polynomialReduce (Power (baseSimplified, exponent))

let rec private deriveCore (variable: string) (expr: Expression) : Expression =
    match expr with
    | Number _ -> Number 0
    | Variable name -> if name = variable then Number 1 else Number 0
    | Sum (left, right) ->
        simplify (Sum (deriveCore variable left, deriveCore variable right))
    | Difference (left, right) ->
        simplify (Difference (deriveCore variable left, deriveCore variable right))
    | Product (left, right) ->
        let derivativeLeft = deriveCore variable left
        let derivativeRight = deriveCore variable right
        match derivativeLeft, derivativeRight with
        | Number 0, Number 0 -> Number 0
        | Number 0, _ -> simplify (Product (left, derivativeRight))
        | _, Number 0 -> simplify (Product (derivativeLeft, right))
        | _ -> simplify (Sum (Product (derivativeLeft, right), Product (left, derivativeRight)))
    | Power (baseExpression, exponent) ->
        match exponent with
        | 0 -> Number 0
        | 1 -> deriveCore variable baseExpression
        | n ->
            let derivativeBase = deriveCore variable baseExpression
            match derivativeBase with
            | Number 0 -> Number 0
            | _ ->
                simplify (Product (Number n, Product (Power (baseExpression, n - 1), derivativeBase)))

let derive (variable: string) (expression: Expression) : Expression =
    let simplified = simplify expression
    simplify (deriveCore variable simplified)

type private Context =
    | AddLeft
    | AddRight
    | MultiplyLeft
    | MultiplyRight
    | PowerBase

let private precedence (expr: Expression) : int =
    match expr with
    | Sum _ | Difference _ -> 0
    | Product _ -> 1
    | Power _ -> 2
    | Number _ | Variable _ -> 3

let private needsParentheses (context: Context) (child: Expression) : bool =
    let level = precedence child
    match context with
    | AddLeft -> false
    | AddRight -> level = 0
    | MultiplyLeft -> level = 0
    | MultiplyRight -> level <= 1
    | PowerBase -> level <= 2

let format (expr: Expression) : string =
    let rec render (current: Expression) : string =
        match current with
        | Number value when value < 0 -> "(" + string value + ")"
        | Number value -> string value
        | Variable name -> name
        | Sum (left, right) ->
            renderOperand AddLeft left + " + " + renderOperand AddRight right
        | Difference (left, right) ->
            renderOperand AddLeft left + " - " + renderOperand AddRight right
        | Product (left, right) ->
            renderOperand MultiplyLeft left + " * " + renderOperand MultiplyRight right
        | Power (baseExpression, exponent) ->
            renderOperand PowerBase baseExpression + "^" + string exponent
    and renderOperand (context: Context) (child: Expression) : string =
        let text = render child
        if needsParentheses context child then "(" + text + ")" else text
    render expr
