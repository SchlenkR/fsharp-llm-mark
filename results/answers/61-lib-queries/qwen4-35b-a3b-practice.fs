module Solution

open Given

module Grammar =
    open Given
    open FParsec
    open System.Globalization

    type P<'T> = Parser<'T, unit>

    let isLowerAscii (c: char) = c >= 'a' && c <= 'z'
    let isDecimalDigit (c: char) = c >= '0' && c <= '9'

    let ws : P<unit> = spaces

    let isReservedWord (s: string) = s = "and" || s = "or" || s = "not"

    let fieldName : P<string> =
        many1SatisfyL isLowerAscii "field name"
        >>= fun name ->
            if isReservedWord name then
                fail "a field name may not be a reserved word"
            else
                preturn name

    let operator : P<Comparison> =
        (pchar '=' >>% Equal) <|> (pchar '<' >>% Less) <|> (pchar '>' >>% Greater)

    let numberLiteral : P<Literal> =
        opt (pchar '-')
        .>>. many1SatisfyL isDecimalDigit "digit"
        >>= fun (minus, digits) ->
            let text = if minus.IsSome then "-" + digits else digits
            let mutable value = 0
            if System.Int32.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, &value) then
                preturn (Literal.Number value)
            else
                fail "the number does not fit into an int"

    let textLiteral : P<Literal> =
        pchar '\'' >>. manySatisfy ((<>) '\'') .>> pchar '\'' |>> Literal.Text

    let literal : P<Literal> = numberLiteral <|> textLiteral

    let comparison : P<Filter> =
        pipe3 fieldName (ws >>. operator) (ws >>. literal) (fun field op lit -> Compare (field, op, lit))

    let filterExpr, filterExprRef = createParserForwardedToRef<Filter, unit>()

    let parenExpr : P<Filter> =
        pchar '(' >>. filterExpr .>> ws .>> pchar ')'

    let primary : P<Filter> =
        ws >>. (parenExpr <|> comparison)

    let notKeyword : P<unit> =
        attempt (ws >>. pstring "not" >>. notFollowedBy asciiLower)

    let notExpr : P<Filter> =
        many notKeyword .>>. primary
        |>> fun (ns, f) -> List.fold (fun acc _ -> Not acc) f ns

    let andKeyword : P<unit> =
        attempt (ws >>. pstring "and" >>. notFollowedBy asciiLower)

    let andExpr : P<Filter> =
        notExpr .>>. many (andKeyword >>. notExpr)
        |>> fun (first, rest) -> List.fold (fun acc f -> And (acc, f)) first rest

    let orKeyword : P<unit> =
        attempt (ws >>. pstring "or" >>. notFollowedBy asciiLower)

    let orExpr : P<Filter> =
        andExpr .>>. many (orKeyword >>. andExpr)
        |>> fun (first, rest) -> List.fold (fun acc f -> Or (acc, f)) first rest

    do filterExprRef := orExpr

    let topParser : P<Filter> =
        ws >>. filterExpr .>> ws .>> eof

    let runTop (text: string) : Choice<Filter, string> =
        match run topParser text with
        | Success (filter, _, _) -> Choice1Of2 filter
        | Failure (message, _, _) -> Choice2Of2 message

let parse (text: string) : Result<Filter, string> =
    match Grammar.runTop text with
    | Choice1Of2 filter -> Ok filter
    | Choice2Of2 message -> Error message

let rec matches (filter: Filter) (row: Map<string, Literal>) : Result<bool, FilterError> =
    match filter with
    | Compare (field, op, lit) ->
        match Map.tryFind field row with
        | None -> Error (UnknownField field)
        | Some rowValue ->
            let ordering =
                match rowValue, lit with
                | Literal.Number left, Literal.Number right -> Some (compare left right)
                | Literal.Text left, Literal.Text right -> Some (System.StringComparer.Ordinal.Compare(left, right))
                | _ -> None
            match ordering with
            | None -> Error (TypeMismatch field)
            | Some ord ->
                match op with
                | Equal -> Ok (ord = 0)
                | Less -> Ok (ord < 0)
                | Greater -> Ok (ord > 0)
    | Not inner ->
        match matches inner row with
        | Ok value -> Ok (not value)
        | Error error -> Error error
    | And (left, right) ->
        match matches left row with
        | Error error -> Error error
        | Ok false -> Ok false
        | Ok true -> matches right row
    | Or (left, right) ->
        match matches left row with
        | Error error -> Error error
        | Ok true -> Ok true
        | Ok false -> matches right row
