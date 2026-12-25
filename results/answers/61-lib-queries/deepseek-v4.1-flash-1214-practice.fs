module Solution

open FParsec
open Given
open System.Globalization

type P<'a> = Parser<'a, unit>

let ws : P<unit> = spaces

let pword : P<string> = many1Satisfy isAsciiLower

let pkeyword (kw: string) : P<unit> =
    attempt (pword >>= fun s -> if s = kw then preturn () else pzero) .>> ws

let pfield : P<string> =
    (pword >>= fun s ->
        if s = "and" || s = "or" || s = "not" then pzero
        else preturn s) .>> ws

let pnumber : P<Literal> =
    let digits = many1Satisfy isDigit
    (opt (pchar '-') .>>. digits) >>= fun (sgn, ds) ->
        let s =
            match sgn with
            | Some _ -> "-" + ds
            | None -> ds
        match System.Int32.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture) with
        | true, n -> preturn (Literal.Number n)
        | _ -> pzero

let ptextContent : P<string> =
    fun stream ->
        let cs = stream.ReadCharsOrNewlinesWhile((fun c -> c <> '\''), false)
        Reply(if isNull cs then "" else cs)

let ptext : P<Literal> =
    between (pchar '\'') (pchar '\'') ptextContent |>> Literal.Text

let pliteral : P<Literal> =
    (pnumber <|> ptext) .>> ws

let pop : P<Comparison> =
    ((pchar '=' >>% Equal)
     <|> (pchar '<' >>% Less)
     <|> (pchar '>' >>% Greater)) .>> ws

let pcomparison : P<Filter> =
    pfield .>>. pop .>>. pliteral |>> fun ((field, op), lit) ->
        Compare(field, op, lit)

let pexpr, pexprRef = createParserForwardedToRef<Filter, unit>()

let pprimary : P<Filter> =
    (between (pchar '(' .>> ws) (pchar ')' .>> ws) pexpr)
    <|> pcomparison

let pnot, pnotRef = createParserForwardedToRef<Filter, unit>()

let pandExpr : P<Filter> =
    chainl1 pnot (pkeyword "and" >>% (fun l r -> And(l, r)))

let porExpr : P<Filter> =
    chainl1 pandExpr (pkeyword "or" >>% (fun l r -> Or(l, r)))

do pnotRef := ((pkeyword "not" >>. pnot) |>> Not) <|> pprimary
do pexprRef := porExpr

let parse (input: string) : Result<Filter, string> =
    match run (ws >>. porExpr .>> eof) input with
    | Success (f, _, _) -> Result.Ok f
    | Failure (msg, _, _) -> Result.Error msg

let matches (filter: Filter) (values: Map<string, Literal>) : Result<bool, FilterError> =
    let rec eval (f: Filter) : Result<bool, FilterError> =
        match f with
        | Compare (field, comp, lit) -> compareValues field comp lit
        | And (l, r) ->
            match eval l with
            | Result.Error e -> Result.Error e
            | Result.Ok false -> Result.Ok false
            | Result.Ok true -> eval r
        | Or (l, r) ->
            match eval l with
            | Result.Error e -> Result.Error e
            | Result.Ok true -> Result.Ok true
            | Result.Ok false -> eval r
        | Not inner ->
            match eval inner with
            | Result.Error e -> Result.Error e
            | Result.Ok b -> Result.Ok (not b)
    and compareValues (field: string) (comp: Comparison) (lit: Literal) : Result<bool, FilterError> =
        match Map.tryFind field values with
        | None -> Result.Error (UnknownField field)
        | Some actual ->
            match actual, lit with
            | Literal.Number a, Literal.Number b ->
                match comp with
                | Equal -> Result.Ok (a = b)
                | Less -> Result.Ok (a < b)
                | Greater -> Result.Ok (a > b)
            | Literal.Text a, Literal.Text b ->
                let c = System.String.CompareOrdinal(a, b)
                match comp with
                | Equal -> Result.Ok (c = 0)
                | Less -> Result.Ok (c < 0)
                | Greater -> Result.Ok (c > 0)
            | _ -> Result.Error (TypeMismatch field)
    eval filter
