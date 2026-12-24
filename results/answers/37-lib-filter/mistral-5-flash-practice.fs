module Solution

open Given
open FParsec

let private keyword (word: string) : Parser<unit, unit> =
    attempt (skipString word .>> notFollowedBy asciiLower) .>> spaces

let private fieldName : Parser<string, unit> =
    many1SatisfyL isAsciiLower "field name"
    >>= fun name ->
        if name = "and" || name = "or" || name = "not" then
            fail "field name (reserved words are not allowed)"
        else
            preturn name
    .>> spaces

let private numberLiteral : Parser<Literal, unit> =
    pipe2 (opt (skipChar '-')) (many1SatisfyL isDigit "decimal digit")
          (fun minus digits ->
              (if minus.IsSome then "-" else "") + digits)
    >>= fun text ->
        match System.Int32.TryParse text with
        | true, value -> preturn (Number value)
        | false, _ -> fail "whole number that fits into an int"
    .>> spaces

let private textLiteral : Parser<Literal, unit> =
    let quotedText : Parser<string, unit> =
        fun stream ->
            if stream.Skip('\'') then
                let text = stream.ReadCharsOrNewlinesWhile((fun c -> c <> '\''), false)
                if stream.Skip('\'') then
                    Reply(text)
                else
                    Reply(ReplyStatus.Error, expectedString "'")
            else
                Reply(ReplyStatus.Error, expectedString "'")

    quotedText |>> Literal.Text .>> spaces

let private literal : Parser<Literal, unit> =
    numberLiteral <|> textLiteral

let private comparisonOperator : Parser<Comparison, unit> =
    (charReturn '=' Equal <|> charReturn '<' Less <|> charReturn '>' Greater)
    .>> spaces

let private filterParser, filterParserRef = createParserForwardedToRef<Filter, unit>()
let private notParser, notParserRef = createParserForwardedToRef<Filter, unit>()

let private comparison : Parser<Filter, unit> =
    pipe3 fieldName comparisonOperator literal
          (fun field operator value -> Compare(field, operator, value))

let private term : Parser<Filter, unit> =
    comparison
    <|> between (skipChar '(' .>> spaces) (skipChar ')' .>> spaces) filterParser

do notParserRef :=
    (keyword "not" >>. notParser |>> Not) <|> term

let private andParser =
    chainl1 notParser (keyword "and" >>% (fun left right -> And(left, right)))

let private orParser =
    chainl1 andParser (keyword "or" >>% (fun left right -> Or(left, right)))

do filterParserRef := orParser

let private completeParser : Parser<Filter, unit> =
    spaces >>. filterParser .>> eof

let parse (text: string) : Result<Filter, string> =
    match run completeParser text with
    | Success(filter, _, _) -> Result.Ok filter
    | Failure(message, _, _) -> Result.Error message

let matches (row: Map<string, Literal>) (filter: Filter) : Result<bool, FilterError> =
    let applyComparison comparison ordering =
        match comparison with
        | Equal -> ordering = 0
        | Less -> ordering < 0
        | Greater -> ordering > 0

    let rec evaluate current =
        match current with
        | Compare(field, comparison, expected) ->
            match Map.tryFind field row with
            | None -> Result.Error(UnknownField field)
            | Some actual ->
                match actual, expected with
                | Number left, Number right ->
                    Result.Ok(applyComparison comparison (left.CompareTo(right)))
                | Literal.Text left, Literal.Text right ->
                    Result.Ok(applyComparison comparison (System.String.CompareOrdinal(left, right)))
                | Number _, Literal.Text _
                | Literal.Text _, Number _ ->
                    Result.Error(TypeMismatch field)
        | Not inner ->
            match evaluate inner with
            | Result.Ok value -> Result.Ok(not value)
            | Result.Error error -> Result.Error error
        | And(left, right) ->
            match evaluate left with
            | Result.Ok false -> Result.Ok false
            | Result.Ok true -> evaluate right
            | Result.Error error -> Result.Error error
        | Or(left, right) ->
            match evaluate left with
            | Result.Ok true -> Result.Ok true
            | Result.Ok false -> evaluate right
            | Result.Error error -> Result.Error error

    evaluate filter
