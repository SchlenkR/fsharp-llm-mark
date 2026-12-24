module Solution

open Given
open FParsec

let private keyword text : Parser<unit, unit> =
    attempt (skipString text .>> notFollowedBy asciiLower) .>> spaces

let private field : Parser<string, unit> =
    attempt (
        many1SatisfyL isAsciiLower "field name" .>> spaces >>= fun name ->
            if name = "and" || name = "or" || name = "not" then
                pzero
            else
                preturn name
    )

let private numberLiteral : Parser<Literal, unit> =
    (opt (pchar '-') .>>. many1SatisfyL isDigit "decimal digit") .>> spaces >>= fun (sign, digits) ->
        let text =
            match sign with
            | Some '-' -> "-" + digits
            | _ -> digits

        match System.Int32.TryParse(
                text,
                System.Globalization.NumberStyles.AllowLeadingSign,
                System.Globalization.CultureInfo.InvariantCulture) with
        | true, value -> preturn (Number value)
        | _ -> fail "integer literal is outside the range of int"

let private textLiteral : Parser<Literal, unit> =
    fun stream ->
        if not (stream.Skip('\'')) then
            Reply(FParsec.ReplyStatus.Error, expected "'")
        else
            let contentStart = stream.State
            let mutable foundClosingQuote = false
            stream.SkipCharsOrNewlinesUntilString(
                "'", System.Int32.MaxValue, &foundClosingQuote) |> ignore

            if foundClosingQuote then
                let value = stream.ReadFrom(contentStart, false)
                stream.Skip()
                stream.SkipWhitespace() |> ignore
                Reply(Given.Text value)
            else
                Reply(FParsec.ReplyStatus.Error, expected "'")

let private literal : Parser<Literal, unit> =
    textLiteral <|> numberLiteral

let private comparisonOperator : Parser<Comparison, unit> =
    choice [
        skipChar '=' >>% Equal
        skipChar '<' >>% Less
        skipChar '>' >>% Greater
    ] .>> spaces

let private comparison : Parser<Filter, unit> =
    pipe3 field comparisonOperator literal (fun name operation value ->
        Compare(name, operation, value))

let expression, expressionRef = createParserForwardedToRef<Filter, unit>()

let private parenthesized : Parser<Filter, unit> =
    between ((skipChar '(') .>> spaces) ((skipChar ')') .>> spaces) expression

let private primary : Parser<Filter, unit> =
    parenthesized <|> comparison

let private unary : Parser<Filter, unit> =
    pipe2 (many (keyword "not")) primary (fun negations value ->
        List.fold (fun filter _ -> Not filter) value negations)

let private andExpression : Parser<Filter, unit> =
    chainl1 unary (keyword "and" >>% (fun left right -> And(left, right)))

let private orExpression : Parser<Filter, unit> =
    chainl1 andExpression (keyword "or" >>% (fun left right -> Or(left, right)))

do expressionRef := orExpression

let private filterParser : Parser<Filter, unit> =
    spaces >>. expression .>> eof

let parse text =
    match run filterParser text with
    | Success(filter, _, _) -> Result.Ok filter
    | Failure(message, _, _) -> Result.Error message

let private compareNumbers operation left right =
    match operation with
    | Equal -> left = right
    | Less -> left < right
    | Greater -> left > right

let private compareTexts operation left right =
    let comparisonResult = System.String.CompareOrdinal(left, right)
    match operation with
    | Equal -> comparisonResult = 0
    | Less -> comparisonResult < 0
    | Greater -> comparisonResult > 0

let private compareLiterals field operation left right =
    match left, right with
    | Number leftNumber, Number rightNumber ->
        Result.Ok(compareNumbers operation leftNumber rightNumber)
    | Given.Text leftText, Given.Text rightText ->
        Result.Ok(compareTexts operation leftText rightText)
    | Number _, Given.Text _
    | Given.Text _, Number _ ->
        Result.Error(TypeMismatch field)

let rec matches row filter =
    match filter with
    | Compare(field, operation, expected) ->
        match Map.tryFind field row with
        | None -> Result.Error(UnknownField field)
        | Some actual -> compareLiterals field operation actual expected
    | Not nested ->
        match matches row nested with
        | Result.Ok value -> Result.Ok(not value)
        | Result.Error error -> Result.Error error
    | And(left, right) ->
        match matches row left with
        | Result.Error error -> Result.Error error
        | Result.Ok false -> Result.Ok false
        | Result.Ok true -> matches row right
    | Or(left, right) ->
        match matches row left with
        | Result.Error error -> Result.Error error
        | Result.Ok true -> Result.Ok true
        | Result.Ok false -> matches row right
