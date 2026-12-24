module Solution

open Given
open FParsec

// ---------------------------------------------------------------------------
// Parsing
// ---------------------------------------------------------------------------

let private ws : Parser<unit, unit> = spaces

let private isFieldNameChar (c: char) = c >= 'a' && c <= 'z'

let private keywords = set [ "and"; "or"; "not" ]

let private fieldName : Parser<string, unit> =
    many1SatisfyL isFieldNameChar "field name"
    >>= fun name -> if Set.contains name keywords then pzero else preturn name

let private comparisonOp : Parser<Comparison, unit> =
    choice [ stringReturn "=" Equal
             stringReturn "<" Less
             stringReturn ">" Greater ]

let private parseIntoLiteral (minus: bool) (digits: string) : Literal =
    let text = (if minus then "-" else "") + digits
    match System.Int32.TryParse(text) with
    | true, value -> Number value
    | _ -> failwith "number does not fit into an int"

let private numberLiteral : Parser<Literal, unit> =
    let p = pipe2 (opt (skipChar '-')) (many1SatisfyL isDigit "decimal digit") (fun minus digits -> parseIntoLiteral minus.IsSome digits)
    fun stream ->
        try
            p stream
        with
        | _ -> Reply(Error, messageError "number does not fit into an int")

let private textLiteral : Parser<Literal, unit> =
    between (skipChar '\'') (skipChar '\'') (manySatisfy ((<>) '\''))
    |>> Literal.Text

let private literal : Parser<Literal, unit> = numberLiteral <|> textLiteral

let private comparison : Parser<Filter, unit> =
    ws >>. pipe3 fieldName (ws >>. comparisonOp) (ws >>. literal)
          (fun field op lit -> Compare(field, op, lit))
    .>> ws

let private filter, filterRef = createParserForwardedToRef<Filter, unit>()

let private notExpr, notExprRef = createParserForwardedToRef<Filter, unit>()

let private buildGrammar () =
    let notFollowedByLetter = notFollowedBy (satisfy isAsciiLower)

    let parenthesized =
        ws >>. skipChar '(' >>. ws >>. filter .>> skipChar ')' .>> ws

    let simple = comparison <|> parenthesized

    notExprRef := attempt (pstring "not" >>. notFollowedByLetter >>. ws >>. (notExpr <|> simple) |>> Not)

    let primary = notExpr <|> simple

    let andOp = attempt (pstring "and" >>. notFollowedByLetter >>. ws >>% (fun l r -> And(l, r)))

    let orOp = attempt (pstring "or" >>. notFollowedByLetter >>. ws >>% (fun l r -> Or(l, r)))

    filterRef := chainl1 (chainl1 primary andOp) orOp

do
    buildGrammar ()

let private topParser : Parser<Filter, unit> = ws >>. filter .>> eof

let parse (text: string) : Result<Filter, string> =
    match run topParser text with
    | Success(f, _, _) -> Result.Ok f
    | Failure(errorMsg, _, _) -> Result.Error errorMsg

// ---------------------------------------------------------------------------
// Matching
// ---------------------------------------------------------------------------

let private applyComparison<'T when 'T : comparison> (cmp: Comparison) (left: 'T) (right: 'T) =
    match cmp with
    | Equal -> left = right
    | Less -> left < right
    | Greater -> left > right

let private compareLiterals (field: string) (cmp: Comparison) (left: Literal) (right: Literal) =
    match left, right with
    | Number l, Number r -> Result.Ok(applyComparison cmp l r)
    | Text l, Text r -> Result.Ok(applyComparison cmp l r)
    | _ -> Result.Error(TypeMismatch field)

let rec private eval (row: Map<string, Literal>) (f: Filter) : Result<bool, FilterError> =
    match f with
    | Compare(field, cmp, lit) ->
        match Map.tryFind field row with
        | None -> Result.Error(UnknownField field)
        | Some value -> compareLiterals field cmp value lit
    | Not inner ->
        match eval row inner with
        | Result.Error err -> Result.Error err
        | Result.Ok false -> Result.Ok true
        | Result.Ok true -> Result.Ok false
    | And(left, right) ->
        match eval row left with
        | Result.Error err -> Result.Error err
        | Result.Ok false -> Result.Ok false
        | Result.Ok true -> eval row right
    | Or(left, right) ->
        match eval row left with
        | Result.Error err -> Result.Error err
        | Result.Ok true -> Result.Ok true
        | Result.Ok false -> eval row right

let matches (row: Map<string, Literal>) (f: Filter) : Result<bool, FilterError> =
    eval row f
