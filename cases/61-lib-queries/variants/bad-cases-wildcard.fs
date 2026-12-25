module Solution

open System.Globalization
open FParsec
open Given

let private reserved = set ["and"; "or"; "not"]

let private word = many1Satisfy isAsciiLower .>> spaces
let private keyword name = attempt (word >>= fun it -> if it = name then preturn () else fail $"expected {name}")
let private symbol text = pstring text >>. spaces

let private field: Parser<string, unit> =
    attempt (word >>= fun it -> if reserved.Contains it then fail $"{it} is a reserved word" else preturn it)

let private comparison =
    choice [
        symbol "=" >>% Equal
        symbol "<" >>% Less
        symbol ">" >>% Greater
    ]

let private number =
    many1Satisfy2L (fun it -> it = '-' || isDigit it) isDigit "number"
    >>= fun text ->
        match System.Int32.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture) with
        | true, value -> preturn (Literal.Number value)
        | _ -> fail $"{text} is no int"

let private text = between (pchar '\'') (pchar '\'') (manySatisfy ((<>) '\'')) |>> Literal.Text
let private literal = (number <|> text) .>> spaces

let private filter, private filterRef = createParserForwardedToRef<Filter, unit> ()

let private operand, private operandRef = createParserForwardedToRef<Filter, unit> ()

operandRef.Value <-
    choice [
        keyword "not" >>. operand |>> Not
        between (symbol "(") (symbol ")") filter
        pipe3 field comparison literal (fun name operator value -> Compare (name, operator, value))
    ]

let private conjunction = chainl1 operand (keyword "and" >>% fun left right -> And (left, right))
filterRef.Value <- chainl1 conjunction (keyword "or" >>% fun left right -> Or (left, right))

let parse input =
    match run (spaces >>. filter .>> eof) input with
    | Success (value, _, _) -> Result.Ok value
    | Failure (message, _, _) -> Result.Error message

let private decide comparison left right =
    match comparison with
    | Equal -> left = right
    | Less -> left < right
    | Greater -> left > right

let rec matches filter (row: Map<string, Literal>) =
    match filter with
    | Compare (field, comparison, expected) ->
        match Map.tryFind field row, expected with
        | None, _ -> Result.Error (UnknownField field)
        | Some (Literal.Number found), Literal.Number wanted -> Result.Ok (decide comparison found wanted)
        | Some (Literal.Text found), Literal.Text wanted -> Result.Ok (decide comparison found wanted)
        | Some (Literal.Number _), Literal.Text _
        | Some (Literal.Text _), Literal.Number _ -> Result.Error (TypeMismatch field)
    | Not inner -> matches inner row |> Result.map not
    | And (left, right) -> matches left row |> Result.bind (fun it -> if it then matches right row else Result.Ok false)
    | _ ->
        let left, right = match filter with Or (left, right) -> left, right | _ -> filter, filter
        matches left row |> Result.bind (fun it -> if it then Result.Ok true else matches right row)
