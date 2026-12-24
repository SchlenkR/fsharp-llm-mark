module Solution

open Given

type Check<'a, 'problem> = Result<'a, Issue<'problem> list>

let ensure problem condition =
    if condition then
        Ok ()
    else
        Error [ { Path = []; Problem = problem } ]

let field name check =
    match check with
    | Ok value -> Ok value
    | Error issues ->
        issues
        |> List.map (fun issue -> { issue with Path = name :: issue.Path })
        |> Error

let each check items =
    let values = ResizeArray()
    let issues = ResizeArray()

    items
    |> List.iteri (fun index item ->
        match check item with
        | Ok value -> values.Add value
        | Error itemIssues ->
            itemIssues
            |> List.iter (fun issue ->
                issues.Add { issue with Path = string index :: issue.Path }))

    if issues.Count = 0 then
        Ok (List.ofSeq values)
    else
        Error (List.ofSeq issues)

type ValidateBuilder() =
    member _.Return(value) = Ok value
    member _.ReturnFrom(check: Check<'a, 'problem>) : Check<'a, 'problem> = check
    member _.Zero() = Ok ()

    member _.Bind(check: Check<'a, 'problem>, next: 'a -> Check<'b, 'problem>) : Check<'b, 'problem> =
        match check with
        | Ok value -> next value
        | Error issues -> Error issues

    member _.BindReturn(check: Check<'a, 'problem>, next: 'a -> 'b) : Check<'b, 'problem> =
        match check with
        | Ok value -> Ok (next value)
        | Error issues -> Error issues

    member _.MergeSources(left: Check<'a, 'problem>, right: Check<'b, 'problem>) : Check<'a * 'b, 'problem> =
        match left, right with
        | Ok leftValue, Ok rightValue -> Ok (leftValue, rightValue)
        | Error leftIssues, Error rightIssues -> Error (leftIssues @ rightIssues)
        | Error issues, _ -> Error issues
        | _, Error issues -> Error issues

    member _.Delay(body: unit -> Check<'a, 'problem>) = body
    member _.Run(body: unit -> Check<'a, 'problem>) : Check<'a, 'problem> = body ()

    member _.Combine(first: Check<unit, 'problem>, rest: unit -> Check<'a, 'problem>) : Check<'a, 'problem> =
        match first with
        | Ok () -> rest ()
        | Error issues -> Error issues

let validate = ValidateBuilder()
