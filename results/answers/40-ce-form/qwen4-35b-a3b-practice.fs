module Solution

open Given

type ValidateBuilder() =
    member _.Return(value: 'a) : Result<'a, Issue<'p> list> = Ok value

    member _.ReturnFrom(check: Result<'a, Issue<'p> list>) : Result<'a, Issue<'p> list> = check

    member _.Bind(check: Result<'a, Issue<'p> list>, next: 'a -> Result<'b, Issue<'p> list>) : Result<'b, Issue<'p> list> =
        match check with
        | Ok value -> next value
        | Error issues -> Error issues

    member _.MergeSources(left: Result<'a, Issue<'p> list>, right: Result<'b, Issue<'p> list>) : Result<'a * 'b, Issue<'p> list> =
        match left, right with
        | Ok a, Ok b -> Ok (a, b)
        | Error leftIssues, Error rightIssues -> Error (leftIssues @ rightIssues)
        | Error issues, _ -> Error issues
        | _, Error issues -> Error issues

    member _.Zero() : Result<unit, Issue<'p> list> = Ok ()

    member _.Delay(body: unit -> Result<'a, Issue<'p> list>) : Result<'a, Issue<'p> list> = body ()

    member _.Combine(first: Result<unit, Issue<'p> list>, rest: Result<'a, Issue<'p> list>) : Result<'a, Issue<'p> list> =
        match first with
        | Ok () -> rest
        | Error issues -> Error issues

let validate = ValidateBuilder()

/// Fails with the given problem and an empty path when the condition is false.
let ensure (problem: 'problem) (condition: bool) : Result<unit, Issue<'problem> list> =
    if condition then
        Ok ()
    else
        Error [{ Path = []; Problem = problem }]

/// Puts the name in front of the path of every issue in the check.
let field (name: string) (check: Result<'a, Issue<'problem> list>) : Result<'a, Issue<'problem> list> =
    match check with
    | Ok value -> Ok value
    | Error issues ->
        Error (List.map (fun issue -> { issue with Path = name :: issue.Path }) issues)

/// Applies the function to every item, keeping all issues in the order of the items.
let each (f: 'a -> Result<'b, Issue<'problem> list>) (items: 'a list) : Result<'b list, Issue<'problem> list> =
    let indexed = List.mapi (fun index item -> (index, f item)) items

    let issues =
        List.collect
            (fun (index, check) ->
                match check with
                | Error itemIssues ->
                    itemIssues |> List.map (fun issue -> { issue with Path = string index :: issue.Path })
                | Ok _ -> [])
            indexed

    if List.isEmpty issues then
        Ok (List.choose (fun (_, check) -> match check with Ok value -> Some value | Error _ -> None) indexed)
    else
        Error issues
