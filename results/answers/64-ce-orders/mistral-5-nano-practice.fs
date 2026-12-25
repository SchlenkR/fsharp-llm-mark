module Solution

open Given

type ValidateBuilder() =
    member _.Return(value: 'value) : Check<'value, 'problem> =
        Ok value

    member _.ReturnFrom(check: Check<'value, 'problem>) : Check<'value, 'problem> =
        check

    member _.Bind(
        check: Check<'value, 'problem>,
        next: 'value -> Check<'next, 'problem>
    ) : Check<'next, 'problem> =
        match check with
        | Ok value -> next value
        | Error issues -> Error issues

    member _.MergeSources(
        left: Check<'left, 'problem>,
        right: Check<'right, 'problem>
    ) : Check<'left * 'right, 'problem> =
        match left, right with
        | Ok leftValue, Ok rightValue -> Ok(leftValue, rightValue)
        | Error leftIssues, Error rightIssues -> Error(leftIssues @ rightIssues)
        | Error leftIssues, Ok _ -> Error leftIssues
        | Ok _, Error rightIssues -> Error rightIssues

let validate = ValidateBuilder()

let ensure (problem: 'problem) (condition: bool) : Check<unit, 'problem> =
    if condition then
        Ok ()
    else
        Error [ { Path = []; Problem = problem } ]

let field (name: string) (check: Check<'value, 'problem>) : Check<'value, 'problem> =
    match check with
    | Ok value -> Ok value
    | Error issues ->
        Error (
            issues
            |> List.map (fun issue ->
                { issue with Path = Field name :: issue.Path })
        )

let each
    (checkItem: 'item -> Check<'value, 'problem>)
    (items: 'item list)
    : Check<'value list, 'problem> =
    let index, values, issueGroups, failed =
        items
        |> List.fold
            (fun (index, values, issueGroups, failed) item ->
                match checkItem item with
                | Ok value ->
                    (index + 1, value :: values, issueGroups, failed)
                | Error issues ->
                    let prefixed =
                        issues
                        |> List.map (fun issue ->
                            { issue with Path = Item index :: issue.Path })
                    (index + 1, values, prefixed :: issueGroups, true))
            (0, [], [], false)

    if failed then
        Error (List.concat (List.rev issueGroups))
    else
        Ok (List.rev values)
