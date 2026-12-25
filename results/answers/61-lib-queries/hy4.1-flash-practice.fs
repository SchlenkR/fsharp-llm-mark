module Solution

open Given
open System.Globalization
open System.Text
open FParsec

type private P<'t> = Parser<'t, unit>

let private isReservedWord = function
    | "and" | "or" | "not" -> true
    | _ -> false

let private ws : P<unit> = spaces

let private keyword (word: string) : P<unit> =
    fun stream ->
        let state = stream.State
        if stream.Skip(word) && not (isAsciiLower (stream.Peek())) then
            stream.SkipWhitespace() |> ignore
            Reply(())
        else
            stream.BacktrackTo(state)
            Reply(Error, expected ("'" + word + "'"))

let private fieldName : P<string> =
    let name : P<string> = many1SatisfyL isAsciiLower "field name"
    fun stream ->
        let state = stream.State
        let reply = name stream
        if reply.Status <> Ok then
            reply
        elif isReservedWord reply.Result then
            stream.BacktrackTo(state)
            Reply(Error, expected "field name")
        else
            stream.SkipWhitespace() |> ignore
            Reply(reply.Result)

let private numberLiteral : P<Literal> =
    fun stream ->
        let state = stream.State
        let negative = stream.Skip('-')
        let digits = stream.ReadCharsOrNewlinesWhile(isDigit, false)
        if digits.Length = 0 then
            stream.BacktrackTo(state)
            Reply(Error, expected "integer literal")
        else
            let text = if negative then "-" + digits else digits
            match System.Int32.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture) with
            | true, value -> Reply(Literal.Number value)
            | false, _ ->
                stream.BacktrackTo(state)
                Reply(Error, messageError "integer literal is out of range")

let private textLiteral : P<Literal> =
    fun stream ->
        if not (stream.Match('\'')) then
            Reply(Error, expected "'")
        else
            stream.Skip() // opening quote
            let text = StringBuilder()
            let mutable closed = false
            while not closed && not stream.IsEndOfStream do
                let c = stream.Peek()
                if c = '\'' then
                    closed <- true
                    stream.Skip()
                elif c = '\r' || c = '\n' then
                    text.Append(c) |> ignore
                    if c = '\r' && stream.Peek(1) = '\n' then
                        text.Append('\n') |> ignore
                        stream.Skip(2)
                        stream.RegisterNewline() |> ignore
                    else
                        stream.Skip()
                        stream.RegisterNewline() |> ignore
                else
                    text.Append(c) |> ignore
                    stream.Skip()
            if closed then Reply(Literal.Text(text.ToString()))
            else Reply(Error, expected "'")

let private literal : P<Literal> =
    (numberLiteral <|> textLiteral) .>> ws

let private comparisonOperator : P<Comparison> =
    choice [
        charReturn '=' Equal
        charReturn '<' Less
        charReturn '>' Greater
    ] .>> ws

let private comparison : P<Filter> =
    pipe3 fieldName comparisonOperator literal (fun field op value -> Compare(field, op, value))

let private expr, exprRef = createParserForwardedToRef<Filter, unit>()
let private prefixed, prefixedRef = createParserForwardedToRef<Filter, unit>()

let private atom : P<Filter> =
    comparison <|>
    between (skipChar '(' .>> ws) (skipChar ')' .>> ws) expr

do prefixedRef := ((keyword "not" >>. prefixed) |>> Not) <|> atom

let private andExpr : P<Filter> =
    chainl1 prefixed (keyword "and" >>% fun left right -> And(left, right))

let private orExpr : P<Filter> =
    chainl1 andExpr (keyword "or" >>% fun left right -> Or(left, right))

do exprRef := orExpr

let private filterParser : P<Filter> = ws >>. expr .>> eof

let parse (text: string) : Result<Filter, string> =
    match run filterParser text with
    | Success(result, _, _) -> Result.Ok result
    | Failure(message, _, _) -> Result.Error message

let matches (filter: Filter) (row: Map<string, Literal>) : Result<bool, FilterError> =
    let applyComparison (comparison: Comparison) (order: int) : bool =
        match comparison with
        | Equal -> order = 0
        | Less -> order < 0
        | Greater -> order > 0

    let rec evaluate filter =
        match filter with
        | Compare(field, comparison, expected) ->
            match Map.tryFind field row with
            | None -> Result.Error(UnknownField field)
            | Some actual ->
                match actual, expected with
                | Literal.Number x, Literal.Number y ->
                    Result.Ok(applyComparison comparison (compare x y))
                | Literal.Number _, Literal.Text _ ->
                    Result.Error(TypeMismatch field)
                | Literal.Text _, Literal.Number _ ->
                    Result.Error(TypeMismatch field)
                | Literal.Text x, Literal.Text y ->
                    Result.Ok(applyComparison comparison (System.String.CompareOrdinal(x, y)))
        | Not inner ->
            match evaluate inner with
            | Result.Ok value -> Result.Ok(not value)
            | Result.Error err -> Result.Error err
        | And(left, right) ->
            match evaluate left with
            | Result.Error err -> Result.Error err
            | Result.Ok false -> Result.Ok false
            | Result.Ok true -> evaluate right
        | Or(left, right) ->
            match evaluate left with
            | Result.Error err -> Result.Error err
            | Result.Ok true -> Result.Ok true
            | Result.Ok false -> evaluate right
    evaluate filter
