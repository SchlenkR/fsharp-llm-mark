module Solution

open System
open FParsec
open Given

// All parsers in this module use FParsec's unit user state.  Token parsers
// consume following whitespace, so whitespace is optional between tokens.
type private FilterParser<'a> = Parser<'a, unit>

let private ws: FilterParser<unit> =
    skipMany (skipChar ' ')

let private keyword (word: string): FilterParser<unit> =
    // A keyword must not be just the prefix of a field name.  The attempt is
    // important: looking at the following character must not consume the
    // keyword when this parser is used as an alternative.
    attempt (skipString word .>> notFollowedBy asciiLower) .>> ws

let private fieldName: FilterParser<string> =
    many1SatisfyL (fun c -> c >= 'a' && c <= 'z') "field name"
    >>= fun name ->
        if name = "and" || name = "or" || name = "not" then
            fail "field name (and, or and not are reserved)"
        else
            preturn name
    .>> ws

let private comparisonOperator: FilterParser<Comparison> =
    (charReturn '=' Comparison.Equal
     <|> charReturn '<' Comparison.Less
     <|> charReturn '>' Comparison.Greater)
    .>> ws

let private integerValue (negative: bool) (digits: string): int option =
    // Accumulate against the appropriate positive limit.  This also handles
    // Int32.MinValue without negating an unrepresentable positive int.
    let limit = if negative then 2147483648L else 2147483647L
    let mutable value = 0L
    let mutable fits = true
    for c in digits do
        if fits then
            let digit = int64 (int c - int '0')
            if value > (limit - digit) / 10L then
                fits <- false
            else
                value <- value * 10L + digit
    if not fits then
        None
    elif negative then
        if value = 2147483648L then Some Int32.MinValue
        else Some(-int value)
    else
        Some(int value)

let private numberLiteral: FilterParser<Literal> =
    (opt (pchar '-') .>>. many1SatisfyL (fun c -> c >= '0' && c <= '9') "decimal digit")
    >>= fun (sign, digits) ->
        let negative =
            match sign with
            | Some _ -> true
            | None -> false
        match integerValue negative digits with
        | Some value -> preturn (Literal.Number value)
        | None -> fail "whole number that fits into an int"
    .>> ws

// Read the contents without FParsec's usual newline normalization.  In
// particular, a quoted text is data, not a sequence of parser tokens.
let private quotedText: FilterParser<string> =
    fun (stream: CharStream<unit>) ->
        Reply(stream.ReadCharsOrNewlinesWhile((fun c -> c <> '\''), false))

let private textLiteral: FilterParser<Literal> =
    between (skipChar '\'') (skipChar '\'') quotedText
    |>> Literal.Text
    .>> ws

let private literal: FilterParser<Literal> =
    numberLiteral <|> textLiteral

let private comparison: FilterParser<Filter> =
    pipe3 fieldName comparisonOperator literal
        (fun field operator value -> Filter.Compare(field, operator, value))

// The three expression levels are mutually recursive through parentheses.
// Forwarded parsers let us construct the grammar once, without rebuilding
// parsers on every invocation.
let private orExpression, private orExpressionRef =
    createParserForwardedToRef<Filter, unit>()
let private andExpression, private andExpressionRef =
    createParserForwardedToRef<Filter, unit>()
let private notExpression, private notExpressionRef =
    createParserForwardedToRef<Filter, unit>()

let private parenthesized: FilterParser<Filter> =
    between (skipChar '(' .>> ws) (skipChar ')' .>> ws) orExpression

let private primary: FilterParser<Filter> =
    comparison <|> parenthesized

do notExpressionRef :=
    ((keyword "not" >>. notExpression) |>> Filter.Not) <|> primary

do andExpressionRef :=
    chainl1 notExpression (keyword "and" >>% (fun left right -> Filter.And(left, right)))

do orExpressionRef :=
    chainl1 andExpression (keyword "or" >>% (fun left right -> Filter.Or(left, right)))

let private filterParser: FilterParser<Filter> =
    ws >>. orExpression .>> eof

let parse (text: string): Result<Filter, string> =
    match run filterParser text with
    | ParserResult.Success(value, _, _) -> Result.Ok value
    | ParserResult.Failure(message, _, _) -> Result.Error message

let rec matches (filter: Filter) (row: Map<string, Literal>): Result<bool, FilterError> =
    match filter with
    | Filter.Compare(field, operator, expected) ->
        match row.TryFind field with
        | None -> Result.Error(FilterError.UnknownField field)
        | Some actual ->
            // Keep these matches exhaustive over the currently declared
            // cases, without a wildcard.  If Filter or Comparison is extended,
            // the compiler will then warn about the missing case here.
            let ordering =
                match actual, expected with
                | Literal.Number left, Literal.Number right ->
                    Some (if left < right then -1 elif left > right then 1 else 0)
                | Literal.Text left, Literal.Text right ->
                    Some(String.CompareOrdinal(left, right))
                | Literal.Number _, Literal.Text _
                | Literal.Text _, Literal.Number _ -> None
            match ordering with
            | None -> Result.Error(FilterError.TypeMismatch field)
            | Some order ->
                match operator with
                | Comparison.Equal -> Result.Ok(order = 0)
                | Comparison.Less -> Result.Ok(order < 0)
                | Comparison.Greater -> Result.Ok(order > 0)
    | Filter.Not inner ->
        match matches inner row with
        | Result.Ok value -> Result.Ok(not value)
        | Result.Error error -> Result.Error error
    | Filter.And(left, right) ->
        match matches left row with
        | Result.Error error -> Result.Error error
        | Result.Ok false -> Result.Ok false
        | Result.Ok true -> matches right row
    | Filter.Or(left, right) ->
        match matches left row with
        | Result.Error error -> Result.Error error
        | Result.Ok true -> Result.Ok true
        | Result.Ok false -> matches right row
