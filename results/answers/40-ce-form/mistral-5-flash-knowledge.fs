module Solution

open Given

type Check<'value, 'problem> = Result<'value, Issue<'problem> list>

let ensure problem condition : Check<unit, 'problem> =
    if condition then
        Ok ()
    else
        Error [ { Path = []; Problem = problem } ]

let field name (check: Check<'value, 'problem>) : Check<'value, 'problem> =
    match check with
    | Ok value -> Ok value
    | Error issues ->
        issues
        |> List.map (fun issue -> { issue with Path = name :: issue.Path })
        |> Error

let each (checkItem: 'item -> Check<'value, 'problem>) (items: 'item list) : Check<'value list, 'problem> =
    items
    |> List.mapi (fun index item ->
        match checkItem item with
        | Ok value -> Ok value
        | Error issues ->
            issues
            |> List.map (fun issue -> { issue with Path = string index :: issue.Path })
            |> Error)
    |> List.fold
        (fun state result ->
            match state, result with
            | Ok values, Ok value -> Ok (value :: values)
            | Ok _, Error issues -> Error issues
            | Error accumulated, Ok _ -> Error accumulated
            | Error accumulated, Error issues -> Error (accumulated @ issues))
        (Ok [])
    |> Result.map List.rev

type ValidateBuilder() =
    member _.Return(value: 'value) : Check<'value, 'problem> =
        Ok value

    member _.ReturnFrom(check: Check<'value, 'problem>) : Check<'value, 'problem> =
        check

    member _.Zero() : Check<unit, 'problem> =
        Ok ()

    member _.Bind(check: Check<'value, 'problem>, continuation: 'value -> Check<'next, 'problem>) : Check<'next, 'problem> =
        match check with
        | Ok value -> continuation value
        | Error issues -> Error issues

    member _.Combine(first: Check<unit, 'problem>, second: Check<'value, 'problem>) : Check<'value, 'problem> =
        match first with
        | Ok () -> second
        | Error issues -> Error issues

    member _.MergeSources(left: Check<'left, 'problem>, right: Check<'right, 'problem>) : Check<'left * 'right, 'problem> =
        match left, right with
        | Ok leftValue, Ok rightValue -> Ok (leftValue, rightValue)
        | Error leftIssues, Ok _ -> Error leftIssues
        | Ok _, Error rightIssues -> Error rightIssues
        | Error leftIssues, Error rightIssues -> Error (leftIssues @ rightIssues)

    member _.BindReturn(check: Check<'value, 'problem>, mapping: 'value -> 'next) : Check<'next, 'problem> =
        match check with
        | Ok value -> Ok (mapping value)
        | Error issues -> Error issues

let validate = ValidateBuilder()
