module Solution

open System
open System.Globalization
open FParsec
open Given

let private isWord name = notFollowedBy (satisfy isAsciiLower) <?> name

let private expression: Parser<Filter, unit> =
    let operators = OperatorPrecedenceParser<Filter, unit, unit>()
    let afterWord = isWord "keyword" >>. spaces
    let token parser = parser .>> spaces

    let name =
        token (many1Satisfy isAsciiLower)
        >>= function
            | "and" | "or" | "not" as word -> fail $"unexpected keyword {word}"
            | name -> preturn name

    let digits = pipe2 (opt (pchar '-')) (many1Satisfy isDigit) (fun sign digits -> (if sign.IsSome then "-" else "") + digits)

    let number =
        digits >>= fun text ->
            match Int32.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture) with
            | true, value -> preturn (Literal.Number value)
            | false, _ -> fail "number too large"

    let quoted = skipChar '\'' >>. manyCharsTill anyChar (skipChar '\'') |>> Literal.Text
    let operator = anyOf "=<>" |>> function '=' -> Equal | '<' -> Less | _ -> Greater
    let comparison = tuple3 name (token operator) (token (number <|> quoted)) |>> Compare

    operators.TermParser <- between (token (pchar '(')) (token (pchar ')')) operators.ExpressionParser <|> comparison
    operators.AddOperator(InfixOperator("or", afterWord, 1, Associativity.Left, fun left right -> Or (left, right)))
    operators.AddOperator(InfixOperator("and", afterWord, 2, Associativity.Left, fun left right -> And (left, right)))
    operators.AddOperator(PrefixOperator("not", afterWord, 3, true, Not))
    operators.ExpressionParser

let parse text =
    match run (spaces >>. expression .>> eof) text with
    | Success (filter, _, _) -> Result.Ok filter
    | Failure (message, _, _) -> Result.Error message

let private test comparison order =
    match comparison with
    | Equal -> order = 0
    | Less -> order < 0
    | Greater -> order > 0

let rec matches filter row : Result<bool, FilterError> =
    match filter with
    | Compare (field, comparison, wanted) ->
        match Map.tryFind field row, wanted with
        | Some (Literal.Number left), Literal.Number right -> Result.Ok (test comparison (compare left right))
        | Some (Literal.Text left), Literal.Text right -> Result.Ok (test comparison (String.CompareOrdinal(left, right)))
        | Some _, _ -> Result.Error (TypeMismatch field)
        | None, _ -> Result.Error (UnknownField field)
    | Not inner -> Result.map not (matches inner row)
    | And (left, right) ->
        match matches left row with
        | Result.Ok true -> matches right row
        | decided -> decided
    | Or (left, right) ->
        match matches left row with
        | Result.Ok false -> matches right row
        | decided -> decided
