module Solution

open Given

let ensure (problem: 'problem) (condition: bool) : Result<unit, Issue<'problem> list> =
    if condition then
        Ok ()
    else
        Error [ { Path = []; Problem = problem } ]

let field (name: string) (check: Result<'a, Issue<'problem> list>) : Result<'a, Issue<'problem> list> =
    match check with
    | Ok value -> Ok value
    | Error issues ->
        issues
        |> List.map (fun err -> { err with Path = name :: err.Path })
        |> Error

let each (check: 'a -> Result<'b, Issue<'problem> list>) (items: 'a list) : Result<'b list, Issue<'problem> list> =
    let rec loop index remaining values errorChunks =
        match remaining with
        | [] ->
            match List.rev errorChunks with
            | [] -> Ok (List.rev values)
            | chunks -> Error (List.concat chunks)
        | item :: rest ->
            match field (string index) (check item) with
            | Ok value -> loop (index + 1) rest (value :: values) errorChunks
            | Error issues -> loop (index + 1) rest values (issues :: errorChunks)

    loop 0 items [] []

type ValidateBuilder() =
    member _.Return(value: 'a) : Result<'a, Issue<'problem> list> =
        Ok value

    member _.ReturnFrom(check: Result<'a, Issue<'problem> list>) : Result<'a, Issue<'problem> list> =
        check

    member _.Zero() : Result<unit, Issue<'problem> list> =
        Ok ()

    member _.Delay(body: unit -> Result<'a, Issue<'problem> list>) : unit -> Result<'a, Issue<'problem> list> =
        body

    member _.Run(body: unit -> Result<'a, Issue<'problem> list>) : Result<'a, Issue<'problem> list> =
        body ()

    member _.Bind(check: Result<'a, Issue<'problem> list>, next: 'a -> Result<'b, Issue<'problem> list>) : Result<'b, Issue<'problem> list> =
        match check with
        | Ok value -> next value
        | Error issues -> Error issues

    member _.BindReturn(check: Result<'a, Issue<'problem> list>, convert: 'a -> 'b) : Result<'b, Issue<'problem> list> =
        match check with
        | Ok value -> Ok (convert value)
        | Error issues -> Error issues

    member _.MergeSources(left: Result<'a, Issue<'problem> list>, right: Result<'b, Issue<'problem> list>) : Result<'a * 'b, Issue<'problem> list> =
        match left, right with
        | Ok leftValue, Ok rightValue -> Ok (leftValue, rightValue)
        | Error issues, Ok _ -> Error issues
        | Ok _, Error issues -> Error issues
        | Error leftIssues, Error rightIssues -> Error (leftIssues @ rightIssues)

    member _.Combine(first: Result<unit, Issue<'problem> list>, rest: unit -> Result<'a, Issue<'problem> list>) : Result<'a, Issue<'problem> list> =
        match first with
        | Ok () -> rest ()
        | Error issues -> Error issues

let validate = ValidateBuilder()
