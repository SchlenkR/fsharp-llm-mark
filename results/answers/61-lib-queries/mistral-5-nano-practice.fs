module Solution

open Given
open FParsec

let private ws : Parser<unit, unit> = spaces

let private token (text: string) : Parser<unit, unit> =
    skipString text .>> ws

// A keyword is a complete lowercase word, not just a prefix of a field name.
let private keyword (text: string) : Parser<unit, unit> =
    (attempt (skipString text .>> notFollowedBy (satisfy isAsciiLower))) .>> ws

let private fieldName : Parser<string, unit> =
    (many1SatisfyL isAsciiLower "field name" >>= fun name ->
        if name = "and" || name = "or" || name = "not" then
            fail "field name"
        else
            preturn name)
    .>> ws

let private comparisonOperator : Parser<Comparison, unit> =
    (choice [skipChar '=' >>% Equal
             skipChar '<' >>% Less
             skipChar '>' >>% Greater]) .>> ws

let private tryInt32 (negative: bool) (digits: string) =
    let significant = digits.TrimStart([| '0' |])
    if significant.Length = 0 then
        Some 0
    elif significant.Length > 10 then
        None
    else
        let mutable magnitude = 0L
        for c in significant do
            magnitude <- magnitude * 10L + int64 (int c - int '0')
        let limit = if negative then 2147483648L else 2147483647L
        if magnitude > limit then
            None
        elif negative && magnitude = 2147483648L then
            Some System.Int32.MinValue
        elif negative then
            Some (int32 (-magnitude))
        else
            Some (int32 magnitude)

let private numberLiteral : Parser<Literal, unit> =
    ((opt (pchar '-') .>>. many1SatisfyL isDigit "decimal digit") >>= fun (sign, digits) ->
        match tryInt32 (Option.isSome sign) digits with
        | Some value -> preturn (Literal.Number value)
        | None -> fail "32-bit signed integer")

// Read quoted text through CharStream so newlines are preserved exactly.
let private textLiteral : Parser<Literal, unit> =
    fun stream ->
        if not (stream.Skip('\'')) then
            Reply(ReplyStatus.Error, expected "'")
        else
            let value =
                stream.ReadCharsOrNewlinesWhile((fun c -> c <> '\''), false)
            if stream.Skip('\'') then
                Reply(Literal.Text value)
            else
                Reply(ReplyStatus.Error, expected "'")

let private literal : Parser<Literal, unit> =
    (numberLiteral <|> textLiteral) .>> ws

let private comparison : Parser<Filter, unit> =
    pipe3 fieldName comparisonOperator literal (fun field comparison value ->
        Compare(field, comparison, value))

let private filterParser, filterRef =
    createParserForwardedToRef<Filter, unit>()

let private primary : Parser<Filter, unit> =
    comparison <|> between (token "(") (token ")") filterParser

let private notParser : Parser<Filter, unit> =
    (many (keyword "not") .>>. primary) |>> fun (operators, filter) ->
        List.foldBack (fun _ inner -> Not inner) operators filter

let private andParser : Parser<Filter, unit> =
    chainl1 notParser (keyword "and" >>% (fun left right -> And(left, right)))

let private orParser : Parser<Filter, unit> =
    chainl1 andParser (keyword "or" >>% (fun left right -> Or(left, right)))

do filterRef := orParser

let private documentParser : Parser<Filter, unit> =
    ws >>. filterParser .>> ws .>> eof

let parse (text: string) : Result<Filter, string> =
    match run documentParser text with
    | Success(filter, _, _) -> Result.Ok filter
    | Failure(message, _, _) -> Result.Error message

let private applyComparison (comparison: Comparison) (ordering: int) : bool =
    match comparison with
    | Equal -> ordering = 0
    | Less -> ordering < 0
    | Greater -> ordering > 0

let private evaluateComparison (field: string) (comparison: Comparison) (actual: Literal) (expected: Literal) : Result<bool, FilterError> =
    match actual, expected with
    | Literal.Number left, Literal.Number right ->
        Result.Ok(applyComparison comparison (compare left right))
    | Literal.Text left, Literal.Text right ->
        Result.Ok(applyComparison comparison (System.String.CompareOrdinal(left, right)))
    | Literal.Number _, Literal.Text _
    | Literal.Text _, Literal.Number _ ->
        Result.Error(TypeMismatch field)

let rec matches (filter: Filter) (row: Map<string, Literal>) : Result<bool, FilterError> =
    match filter with
    | Compare(field, comparison, expected) ->
        match Map.tryFind field row with
        | None -> Result.Error(UnknownField field)
        | Some actual -> evaluateComparison field comparison actual expected
    | Not inner ->
        match matches inner row with
        | Result.Ok value -> Result.Ok(not value)
        | Result.Error error -> Result.Error error
    | And(left, right) ->
        match matches left row with
        | Result.Error error -> Result.Error error
        | Result.Ok false -> Result.Ok false
        | Result.Ok true -> matches right row
    | Or(left, right) ->
        match matches left row with
        | Result.Error error -> Result.Error error
        | Result.Ok true -> Result.Ok true
        | Result.Ok false -> matches right row
