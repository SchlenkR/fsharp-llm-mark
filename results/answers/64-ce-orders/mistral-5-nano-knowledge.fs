module Solution

open Given

let ensure (problem: 'problem) (condition: bool) : Check<unit, 'problem> =
    if condition then
        Ok ()
    else
        Error [{ Path = []; Problem = problem }]

let field (name: string) (check: Check<'value, 'problem>) : Check<'value, 'problem> =
    match check with
    | Ok value -> Ok value
    | Error issues ->
        let prefixed =
            issues
            |> List.map (fun issue ->
                { issue with Path = Field name :: issue.Path })
        Error prefixed

let each
    (checkItem: 'item -> Check<'value, 'problem>)
    (items: 'item list)
    : Check<'value list, 'problem> =
    let values = ResizeArray<'value>()
    let issues = ResizeArray<Issue<'problem>>()
    let mutable failed = false

    items
    |> List.iteri (fun index item ->
        match checkItem item with
        | Ok value ->
            values.Add value
        | Error itemIssues ->
            failed <- true
            for issue in itemIssues do
                issues.Add({ issue with Path = Item index :: issue.Path }))

    if failed then
        Error (List.ofSeq issues)
    else
        Ok (List.ofSeq values)

type ValidateBuilder() =
    member _.Bind
        (check: Check<'value, 'problem>,
         continuation: 'value -> Check<'next, 'problem>)
        : Check<'next, 'problem> =
        match check with
        | Ok value -> continuation value
        | Error issues -> Error issues

    member _.Return(value: 'value) : Check<'value, 'problem> =
        Ok value

    member _.ReturnFrom(check: Check<'value, 'problem>) : Check<'value, 'problem> =
        check

    member _.MergeSources
        (left: Check<'left, 'problem>, right: Check<'right, 'problem>)
        : Check<'left * 'right, 'problem> =
        match left, right with
        | Ok leftValue, Ok rightValue ->
            Ok (leftValue, rightValue)
        | Error leftIssues, Error rightIssues ->
            Error (leftIssues @ rightIssues)
        | Error leftIssues, Ok _ ->
            Error leftIssues
        | Ok _, Error rightIssues ->
            Error rightIssues

    member _.Delay(f: unit -> Check<'value, 'problem>) : Check<'value, 'problem> =
        f()

    member _.Run(check: Check<'value, 'problem>) : Check<'value, 'problem> =
        check

let validate = ValidateBuilder()
