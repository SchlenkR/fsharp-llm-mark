module Solution

open Given

type ValidateBuilder() =
    member _.Return value : Check<'a, 'problem> = Ok value
    member _.ReturnFrom(check: Check<'a, 'problem>) = check
    member _.Bind(check: Check<'a, 'problem>, next: 'a -> Check<'b, 'problem>) = Result.bind next check

    member _.MergeSources(first: Check<'a, 'problem>, second: Check<'b, 'problem>) : Check<'a * 'b, 'problem> =
        match first, second with
        | Ok a, Ok b -> Ok (a, b)
        | Error a, Error b -> Error (a @ b)
        | Error issues, Ok _
        | Ok _, Error issues -> Error issues

let validate = ValidateBuilder()

let ensure problem condition : Check<unit, 'problem> =
    if condition then Ok () else Error [{ Path = []; Problem = problem }]

let private under part (check: Check<'a, 'problem>) : Check<'a, 'problem> =
    check |> Result.mapError (List.map (fun issue -> { issue with Path = part :: issue.Path }))

let field name check = under (Field name) check

let each check items =
    let results = List.map check items

    let failures =
        results
        |> List.choose (function
            | Error issues -> Some issues
            | Ok _ -> None)

    match failures with
    | [] ->
        results
        |> List.choose (function
            | Ok value -> Some value
            | Error _ -> None)
        |> Ok
    | _ ->
        failures
        |> List.mapi (fun index issues -> issues |> List.map (fun issue -> { issue with Path = Item index :: issue.Path }))
        |> List.concat
        |> Error
