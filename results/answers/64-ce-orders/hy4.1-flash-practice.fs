module Solution

open Given

type ValidateBuilder() =
    member _.Return(value: 'value) : Check<'value, 'problem> =
        Ok value

    member _.ReturnFrom(check: Check<'value, 'problem>) : Check<'value, 'problem> =
        check

    member _.Bind
        (
            check: Check<'value, 'problem>,
            next: 'value -> Check<'result, 'problem>
        ) : Check<'result, 'problem> =
        match check with
        | Ok value -> next value
        | Error issues -> Error issues

    member _.BindReturn
        (
            check: Check<'value, 'problem>,
            convert: 'value -> 'result
        ) : Check<'result, 'problem> =
        match check with
        | Ok value -> Ok(convert value)
        | Error issues -> Error issues

    member _.MergeSources
        (
            left: Check<'left, 'problem>,
            right: Check<'right, 'problem>
        ) : Check<'left * 'right, 'problem> =
        match left, right with
        | Ok leftValue, Ok rightValue -> Ok(leftValue, rightValue)
        | Error leftIssues, Error rightIssues -> Error(leftIssues @ rightIssues)
        | Error issues, Ok _ -> Error issues
        | Ok _, Error issues -> Error issues

let validate = ValidateBuilder()

let ensure (problem: 'problem) (condition: bool) : Check<unit, 'problem> =
    if condition then
        Ok()
    else
        Error [ { Path = []; Problem = problem } ]

let field (name: string) (check: Check<'value, 'problem>) : Check<'value, 'problem> =
    match check with
    | Ok value -> Ok value
    | Error issues ->
        Error [ for issue in issues -> { issue with Path = Field name :: issue.Path } ]

let each
    (checkItem: 'item -> Check<'value, 'problem>)
    (items: 'item list)
    : Check<'value list, 'problem> =
    let mutable errorsRev = []

    let values =
        items
        |> List.mapi (fun index item ->
            match checkItem item with
            | Ok value -> Some value
            | Error issues ->
                let located =
                    issues
                    |> List.map (fun issue -> { issue with Path = Item index :: issue.Path })

                errorsRev <- located :: errorsRev
                None)
        |> List.choose id

    match errorsRev |> List.rev |> List.concat with
    | [] -> Ok values
    | issues -> Error issues
