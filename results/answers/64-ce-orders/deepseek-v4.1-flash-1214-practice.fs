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
        Error (issues |> List.map (fun issue -> { issue with Path = Field name :: issue.Path }))

let each (check: 'item -> Check<'value, 'problem>) (items: 'item list) : Check<'value list, 'problem> =
    let values = ResizeArray<'value>()
    let issues = ResizeArray<Issue<'problem>>()
    let mutable failed = false
    let mutable index = 0

    for item in items do
        match check item with
        | Ok value -> values.Add value
        | Error itemIssues ->
            failed <- true
            for issue in itemIssues do
                issues.Add { issue with Path = Item index :: issue.Path }
        index <- index + 1

    if failed then
        Error (List.ofSeq issues)
    else
        Ok (List.ofSeq values)

type ValidateBuilder() =
    member _.Return(value: 'value) : Check<'value, 'problem> =
        Ok value

    member _.ReturnFrom(check: Check<'value, 'problem>) : Check<'value, 'problem> =
        check

    member _.Bind(check: Check<'value, 'problem>, next: 'value -> Check<'result, 'problem>) : Check<'result, 'problem> =
        match check with
        | Ok value -> next value
        | Error issues -> Error issues

    member _.BindReturn(check: Check<'value, 'problem>, mapping: 'value -> 'result) : Check<'result, 'problem> =
        match check with
        | Ok value -> Ok (mapping value)
        | Error issues -> Error issues

    member _.MergeSources(left: Check<'left, 'problem>, right: Check<'right, 'problem>) : Check<'left * 'right, 'problem> =
        match left, right with
        | Ok leftValue, Ok rightValue -> Ok (leftValue, rightValue)
        | Error leftIssues, Error rightIssues -> Error (leftIssues @ rightIssues)
        | Error leftIssues, Ok _ -> Error leftIssues
        | Ok _, Error rightIssues -> Error rightIssues

let validate = ValidateBuilder()
