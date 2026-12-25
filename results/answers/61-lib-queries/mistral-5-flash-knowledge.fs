module Solution

open System
open System.Globalization
open FParsec
open FParsec.Primitives
open FParsec.CharParsers
open Given

private let isFieldChar (c: char) =
    c >= 'a' && c <= 'z'

private let isDecimalDigit (c: char) =
    c >= '0' && c <= '9'

private let createFilterParser () : Parser<Filter, unit> =
    let token (p: Parser<'a, unit>) : Parser<'a, unit> =
        p .>> spaces

    let keyword (word: string) : Parser<unit, unit> =
        token (attempt (pstring word .>> notFollowedBy (satisfy isFieldChar)) |>> ignore)

    let fieldName : Parser<string, unit> =
        token (
            parser {
                let! name = many1Satisfy isFieldChar
                if name = "and" || name = "or" || name = "not" then
                    return! fail "reserved words cannot be used as field names"
                else
                    return name
            }
        )

    let comparisonOperator : Parser<Comparison, unit> =
        token (
            (pchar '=' |>> fun _ -> Equal)
            <|> (pchar '<' |>> fun _ -> Less)
            <|> (pchar '>' |>> fun _ -> Greater)
        )

    let numberLiteral : Parser<Literal, unit> =
        parser {
            let! minus = opt (pchar '-')
            let! digits = many1Satisfy isDecimalDigit
            let text = (if Option.isSome minus then "-" else "") + digits
            match Int32.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture) with
            | true, value -> return Literal.Number value
            | false, _ -> return! fail "integer literal does not fit into an int"
        }

    let textLiteral : Parser<Literal, unit> =
        (between (pchar '\'') (pchar '\'') (manySatisfy (fun c -> c <> '\''))) |>> (fun value -> Literal.Text value)

    let literal : Parser<Literal, unit> =
        token (textLiteral <|> numberLiteral)

    let comparison : Parser<Filter, unit> =
        parser {
            let! field = fieldName
            let! comparisonOp = comparisonOperator
            let! value = literal
            return Compare(field, comparisonOp, value)
        }

    let expression, expressionRef = createParserForwardedToRef<Filter, unit>()
    let notExpression, notExpressionRef = createParserForwardedToRef<Filter, unit>()

    let parenthesized : Parser<Filter, unit> =
        between (token (pchar '(')) (token (pchar ')')) expression

    let primary : Parser<Filter, unit> =
        parenthesized <|> comparison

    let () =
        notExpressionRef := (((keyword "not" >>. notExpression) |>> (fun inner -> Not inner)) <|> primary)

    let andOperator =
        keyword "and" |>> (fun _ -> (fun (left: Filter) (right: Filter) -> And(left, right)))

    let andExpression : Parser<Filter, unit> =
        chainl1 notExpression andOperator

    let orOperator =
        keyword "or" |>> (fun _ -> (fun (left: Filter) (right: Filter) -> Or(left, right)))

    let orExpression : Parser<Filter, unit> =
        chainl1 andExpression orOperator

    let () =
        expressionRef := orExpression

    spaces >>. (expression .>> spaces .>> eof)

private let filterParser : Parser<Filter, unit> = createFilterParser ()

let parse (text: string) : Result<Filter, string> =
    match run filterParser text with
    | Success (filter, _, _) -> Result.Ok filter
    | Failure (message, _, _) -> Result.Error message

let matches (filter: Filter) (row: Map<string, Literal>) : Result<bool, FilterError> =
    let applyComparison (comparison: Comparison) (ordering: int) : bool =
        match comparison with
        | Equal -> ordering = 0
        | Less -> ordering < 0
        | Greater -> ordering > 0

    let rec evaluate (current: Filter) : Result<bool, FilterError> =
        match current with
        | Compare (field, comparison, expected) ->
            match Map.tryFind field row with
            | None -> Result.Error (UnknownField field)
            | Some actual ->
                match actual, expected with
                | (Literal.Number left, Literal.Number right) ->
                    Result.Ok (applyComparison comparison (compare left right))
                | (Literal.Text left, Literal.Text right) ->
                    Result.Ok (applyComparison comparison (System.String.CompareOrdinal(left, right)))
                | (Literal.Number _, Literal.Text _) ->
                    Result.Error (TypeMismatch field)
                | (Literal.Text _, Literal.Number _) ->
                    Result.Error (TypeMismatch field)
        | Not inner ->
            match evaluate inner with
            | Result.Ok value -> Result.Ok (not value)
            | Result.Error error -> Result.Error error
        | And (left, right) ->
            match evaluate left with
            | Result.Error error -> Result.Error error
            | Result.Ok leftResult ->
                if leftResult then evaluate right else Result.Ok false
        | Or (left, right) ->
            match evaluate left with
            | Result.Error error -> Result.Error error
            | Result.Ok leftResult ->
                if leftResult then Result.Ok true else evaluate right

    evaluate filter
