module Solution

open System
open System.Globalization
open FParsec
open Given

let private isAsciiLower (c: char) = c >= 'a' && c <= 'z'
let private isAsciiDigit (c: char) = c >= '0' && c <= '9'
let private ws : Parser<unit, unit> = skipMany (pchar ' ')

let private reservedWords = Set.ofList [ "and"; "or"; "not" ]

let private keyword (word: string) : Parser<unit, unit> =
    (attempt (pstring word .>> notFollowedBy (satisfy isAsciiLower))) >>% ()

let private fieldName : Parser<string, unit> =
    many1Satisfy isAsciiLower >>= (fun name ->
        if Set.contains name reservedWords then
            fail "a reserved word cannot be used as a field name"
        else
            preturn name)

let private integerLiteral : Parser<Literal, unit> =
    ((opt (pchar '-')) .>>. (many1Satisfy isAsciiDigit)) >>= (fun (minus, digits) ->
        let text =
            match minus with
            | Some _ -> "-" + digits
            | None -> digits
        match System.Int32.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture) with
        | true, value -> preturn (Number value)
        | false, _ -> fail "integer literal is outside the range of int")

let private textLiteral : Parser<Literal, unit> =
    between (pchar '\'') (pchar '\'') (manyChars (noneOf "'")) |>> Text

let private literal : Parser<Literal, unit> =
    integerLiteral <|> textLiteral

let private comparisonOp : Parser<Comparison, unit> =
      (pchar '=' >>% Equal)
  <|> (pchar '<' >>% Less)
  <|> (pchar '>' >>% Greater)

let private comparison : Parser<Filter, unit> =
    fieldName >>= (fun name ->
        (ws >>. comparisonOp) >>= (fun op ->
            (ws >>. literal) >>= (fun value ->
                preturn (Compare(name, op, value)))))

let private (expr, exprRef) = createParserForwardedToRef<Filter, unit>()

let private parenthesized : Parser<Filter, unit> =
    between (pchar '(' .>> ws) (ws >>. pchar ')') expr

let private primary : Parser<Filter, unit> =
    comparison <|> parenthesized

let private (notExpr, notExprRef) = createParserForwardedToRef<Filter, unit>()

do notExprRef.Value <- ((keyword "not" >>. ws >>. notExpr) |>> Not) <|> primary

let private chainLeft
    (term: Parser<'a, unit>)
    (separator: Parser<'sep, unit>)
    (combine: 'a -> 'sep -> 'a -> 'a) : Parser<'a, unit> =
    term >>= (fun first ->
        let rec loop acc =
            ((attempt (separator .>>. term)) >>= (fun (sepValue, next) ->
                loop (combine acc sepValue next)))
            <|> (preturn acc)
        loop first)

let private andSeparator : Parser<unit, unit> =
    ws >>. keyword "and" .>> ws

let private orSeparator : Parser<unit, unit> =
    ws >>. keyword "or" .>> ws

let private andExpr : Parser<Filter, unit> =
    chainLeft notExpr andSeparator (fun left () right -> And(left, right))

let private orExpr : Parser<Filter, unit> =
    chainLeft andExpr orSeparator (fun left () right -> Or(left, right))

do exprRef.Value <- orExpr

let parse (text: string) : Result<Filter, string> =
    match run ((ws >>. expr .>> ws) .>> eof) text with
    | Success(filter, _, _) -> Ok filter
    | Failure(message, _, _) -> Error message

let private compareLiterals
    (field: string)
    (op: Comparison)
    (left: Literal)
    (right: Literal) : Result<bool, FilterError> =
    match left, right with
    | Number leftNumber, Number rightNumber ->
        match op with
        | Equal -> Ok (leftNumber = rightNumber)
        | Less -> Ok (leftNumber < rightNumber)
        | Greater -> Ok (leftNumber > rightNumber)
    | Text leftText, Text rightText ->
        let cmp = String.CompareOrdinal(leftText, rightText)
        match op with
        | Equal -> Ok (cmp = 0)
        | Less -> Ok (cmp < 0)
        | Greater -> Ok (cmp > 0)
    | _ -> Error (TypeMismatch field)

let rec matches (row: Map<string, Literal>) (filter: Filter) : Result<bool, FilterError> =
    match filter with
    | Compare(field, op, literal) ->
        match Map.tryFind field row with
        | None -> Error (UnknownField field)
        | Some actual -> compareLiterals field op actual literal
    | Not inner ->
        match matches row inner with
        | Ok value -> Ok (not value)
        | Error error -> Error error
    | And(left, right) ->
        match matches row left with
        | Error error -> Error error
        | Ok false -> Ok false
        | Ok true -> matches row right
    | Or(left, right) ->
        match matches row left with
        | Error error -> Error error
        | Ok true -> Ok true
        | Ok false -> matches row right
