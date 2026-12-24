module Solution

open System
open System.Globalization
open FParsec
open Given

let private isLower c = c >= 'a' && c <= 'z'
let private isDigit c = c >= '0' && c <= '9'

let private ws = skipMany (pchar ' ')

let private keyword word =
    attempt (pstring word .>> notFollowedBy (satisfy isLower)) >>. ws

let private fieldName =
    many1Satisfy isLower
    >>= fun name ->
        if name = "and" || name = "or" || name = "not" then
            fail "Expected a non-reserved field name"
        else
            preturn name

let private numberLiteral =
    (opt (pchar '-') .>>. many1Satisfy isDigit)
    >>= fun (sign, digits) ->
        let text =
            (match sign with
             | Some _ -> "-"
             | None -> "") + digits

        match Int32.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture) with
        | true, value -> preturn (Number value)
        | _ -> fail "The number does not fit into an int"

let private textLiteral =
    between (pchar '\'') (pchar '\'') (manyChars (noneOf "'"))
    |>> Text

let private literal = numberLiteral <|> textLiteral

let private comparisonOperator =
    (pchar '=' |>> fun _ -> Equal)
    <|> (pchar '<' |>> fun _ -> Less)
    <|> (pchar '>' |>> fun _ -> Greater)

let private orOperator =
    keyword "or" |>> fun () left right -> Or(left, right)

let private andOperator =
    keyword "and" |>> fun () left right -> And(left, right)

let rec private expression = orExpression

and private orExpression =
    chainl1 andExpression orOperator

and private andExpression =
    chainl1 unaryExpression andOperator

and private unaryExpression =
    ((keyword "not" >>. unaryExpression) |>> Not) <|> primaryExpression

and private primaryExpression =
    let grouped =
        between
            (pchar '(' >>. ws)
            (ws >>. pchar ')' >>. ws)
            expression

    comparison <|> grouped

and private comparison =
    parser {
        let! field = fieldName
        do! ws
        let! op = comparisonOperator
        do! ws
        let! value = literal
        do! ws
        return Compare(field, op, value)
    }

let private filterParser =
    ws >>. (expression .>> ws .>> eof)

let parse (text: string) : Result<Filter, string> =
    match run filterParser text with
    | Success (filter, _, _) -> Ok filter
    | Failure (message, _, _) -> Error message

let private applyComparison comparison ordering =
    match comparison with
    | Equal -> ordering = 0
    | Less -> ordering < 0
    | Greater -> ordering > 0

let matches (row: Map<string, Literal>) (filter: Filter) : Result<bool, FilterError> =
    let rec evaluate current =
        match current with
        | Compare (field, comparison, expected) ->
            match Map.tryFind field row with
            | None -> Error(UnknownField field)
            | Some actual ->
                match actual, expected with
                | Number left, Number right ->
                    Ok(applyComparison comparison (left.CompareTo(right)))
                | Text left, Text right ->
                    Ok(applyComparison comparison (String.CompareOrdinal(left, right)))
                | _ -> Error(TypeMismatch field)

        | Not inner ->
            evaluate inner |> Result.map not

        | And (left, right) ->
            match evaluate left with
            | Error error -> Error error
            | Ok false -> Ok false
            | Ok true -> evaluate right

        | Or (left, right) ->
            match evaluate left with
            | Error error -> Error error
            | Ok true -> Ok true
            | Ok false -> evaluate right

    evaluate filter
